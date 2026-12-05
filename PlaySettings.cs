using System.Text.Json;

namespace TeamRpg;

internal sealed record PlaySettings(bool CompactBattles = false)
{
    internal static PlaySettings Current { get; private set; } = Load();
    private static string FileName => Path.Combine(Dialogue.ProfileDirectory(), "preferences.json");

    private static PlaySettings Load()
    {
        try
        {
            if (File.Exists(FileName))
                return JsonSerializer.Deserialize<PlaySettings>(File.ReadAllText(FileName)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    private static void Change(Func<PlaySettings, PlaySettings> update)
    {
        string temp = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
            using var access = new FileStream(FileName + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var value = update(Load());
            File.WriteAllText(temp, JsonSerializer.Serialize(value));
            File.Move(temp, FileName, true);
            Current = value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("설정을 저장하지 못했습니다. 다시 시도해 주세요.");
        }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    internal static void Open()
    {
        while (true)
        {
            Console.WriteLine($"\n[표시 설정] 1. 익숙한 전투 · {(Current.CompactBattles ? "간결" : "상세")}");
            Console.WriteLine("0. 돌아가기");
            Console.Write("선택: ");
            switch (Console.ReadLine()?.Trim())
            {
                case null: case "0": return;
                case "1": Change(value => value with { CompactBattles = !value.CompactBattles }); break;
                default: Console.WriteLine("표시된 번호를 입력하세요."); break;
            }
        }
    }
}
