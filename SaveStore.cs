using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace TeamRpg;

public sealed class SaveStore
{
    private const int MaxFileBytes = 4 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly string directory;
    private string? revision;
    public string FilePath { get; }
    public string BackupPath => FilePath + ".bak";
    public bool HasSave => File.Exists(FilePath) || File.Exists(BackupPath);

    public SaveStore(string? directory = null)
    {
        directory ??= Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
        if (string.IsNullOrWhiteSpace(directory))
            directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TeamRpg", "IntoTheAbyss");
        this.directory = Path.GetFullPath(directory);
        FilePath = Path.Combine(this.directory, "save.json");
        try { revision = CurrentRevision(); }
        catch (Exception e) when (IsFileError(e)) { /* 읽기/저장 요청에서 오류를 안내한다. */ }
    }

    public bool TryLoad(out RestoredGame? game, out string message)
    {
        game = null;
        message = "저장된 탐사가 없습니다.";
        try
        {
            if (!HasSave)
                return false;

            using var guard = LockSlot();
            string diskRevision = CurrentRevision();
            var errors = new List<string>();
            foreach (string path in new[] { FilePath, BackupPath })
            {
                if (!File.Exists(path)) continue;
                try
                {
                    game = Read(path);
                    revision = diskRevision;
                    message = path == FilePath ? "저장된 탐사를 불러왔습니다." :
                        "이전 백업에서 탐사를 복원했습니다. " + string.Join(" ", errors);
                    return true;
                }
                catch (Exception e) when (IsFileError(e))
                {
                    errors.Add(Path.GetFileName(path) + " · " + e.Message);
                }
            }
            message = "불러오기에 실패했습니다. " + string.Join(" ", errors);
            return false;
        }
        catch (Exception e) when (IsFileError(e))
        {
            message = "저장 슬롯을 읽을 수 없습니다. " + e.Message;
            return false;
        }
    }

    public bool TrySave(Player player, IReadOnlyList<Item> catalog, WorldCheckpoint world, out string message)
    {
        string? temporary = null;
        try
        {
            var snapshot = SaveSnapshot.Capture(player, catalog, world);
            snapshot.Restore(); // 전체 상태 검증이 끝난 후에만 기존 파일과 교체한다.
            byte[] data = JsonSerializer.SerializeToUtf8Bytes(snapshot, Json);
            if (data.Length > MaxFileBytes)
                throw new InvalidDataException("저장 데이터가 허용 크기를 초과했습니다.");
            Directory.CreateDirectory(directory);
            using var guard = LockSlot();
            string current = CurrentRevision();
            if (revision == null || current != revision)
            {
                message = "저장 파일이 다른 세션에서 변경되었거나 접근할 수 없습니다. 다시 불러온 뒤 저장하세요.";
                return false;
            }

            string hash = Convert.ToHexString(SHA256.HashData(data));
            if (current.StartsWith(hash + ":", StringComparison.Ordinal))
            {
                message = "현재 탐사가 저장되어 있습니다.";
                return true;
            }

            temporary = Path.Combine(directory, ".pending-" + Guid.NewGuid().ToString("N"));
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(data);
                stream.Flush(flushToDisk: true);
            }

            string? preserved = null;
            if (File.Exists(FilePath))
            {
                string backup = BackupPath;
                if (!IsValidSave(FilePath))
                    backup = preserved = PreservationPath();
                else if (File.Exists(BackupPath) && !IsValidSave(BackupPath))
                {
                    preserved = PreservationPath();
                    File.Copy(BackupPath, preserved);
                }
                File.Replace(temporary, FilePath, backup);
            }
            else
                File.Move(temporary, FilePath);

            temporary = null;
            revision = CurrentRevision();
            message = "탐사를 저장했습니다." + (preserved == null ? "" :
                " 이전 파일 원본을 보관했습니다 · " + Path.GetFileName(preserved));
            return true;
        }
        catch (Exception e) when (IsFileError(e))
        {
            message = "탐사를 저장하지 못했습니다. " + e.Message;
            return false;
        }
        finally
        {
            if (temporary != null)
            {
                try { File.Delete(temporary); }
                catch (Exception e) when (IsFileError(e)) { /* 미완성 파일은 불러오기 대상에서 제외한다. */ }
            }
        }
    }

    private FileStream LockSlot() =>
        new(Path.Combine(directory, ".save.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    private string PreservationPath() =>
        Path.Combine(directory, $"save.preserved-{DateTime.UtcNow:yyyyMMddTHHmmss}-{Guid.NewGuid():N}.json");

    private string CurrentRevision() => Fingerprint(FilePath) + ":" + Fingerprint(BackupPath);

    private static string Fingerprint(string path)
    {
        if (!File.Exists(path)) return "-";
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    internal static RestoredGame Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxFileBytes)
            throw new InvalidDataException("너무 큰 저장 파일입니다.");
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var version) ||
            version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number))
            throw new InvalidDataException("저장 형식의 버전이 없습니다.");
        if (number is < 1 or > SaveSnapshot.CurrentVersion)
            throw new InvalidDataException($"지원하지 않는 저장 버전입니다 (v{number}).");
        if (!root.TryGetProperty("world", out var world) || world.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("저장의 세계 진행 상태가 없습니다.");
        bool hasStep = world.TryGetProperty("chapterThreeStep", out var step);
        bool hasConsent = world.TryGetProperty("guideConsent", out var consent);
        if (number == 1 && (hasStep || hasConsent))
            throw new InvalidDataException("제3장 데이터가 이전 저장 버전에 포함되어 있습니다.");
        if (number >= 2 && (!hasStep || step.ValueKind != JsonValueKind.Number ||
            !step.TryGetInt32(out _) || !hasConsent || consent.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)))
            throw new InvalidDataException("저장의 제3장 단계 또는 동의 항목이 없거나 형식이 잘못되었습니다.");
        bool hasSeason = world.TryGetProperty("season", out var season);
        if (hasSeason && (number < 3 || season.ValueKind != JsonValueKind.Object) || number == 3 && !hasSeason)
            throw new InvalidDataException("후속 장의 저장 데이터와 버전이 맞지 않습니다.");
        bool hasRequests = world.TryGetProperty("requests", out var requests);
        if (hasRequests && (number < 4 || requests.ValueKind != JsonValueKind.Object) || number == 4 && !hasRequests)
            throw new InvalidDataException("주민 부탁 기록과 저장 버전이 맞지 않습니다.");

        bool hasRoad = world.TryGetProperty("roadMeetings", out var road);
        if (number == 5 ? !hasRoad || road.ValueKind != JsonValueKind.Object : hasRoad)
            throw new InvalidDataException("길에서 만난 일과 저장 버전이 맞지 않습니다.");

        var snapshot = root.Deserialize<SaveSnapshot>(Json) ?? throw new InvalidDataException("빈 저장 파일입니다.");
        if (number == 1)
        {
            if (snapshot.World == null)
                throw new InvalidDataException("저장의 세계 진행 상태가 없습니다.");
            // v1 본문은 읽기 전용이다. 실제 파일은 다음 성공한 저장에서만 교체한다.
            snapshot = snapshot with
            {
                Version = 2,
                World = snapshot.World with { ChapterThreeStep = 0, GuideConsent = null }
            };
        }
        return snapshot.Restore();
    }

    private static bool IsValidSave(string path)
    {
        try { Read(path); return true; }
        catch (Exception e) when (e is JsonException or InvalidDataException) { return false; }
    }

    private static bool IsFileError(Exception e) =>
        e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException;
}
