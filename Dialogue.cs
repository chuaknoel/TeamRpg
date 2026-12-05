using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TeamRpg;

internal static class Dialogue
{
    internal sealed record Page(string Id, string Title, string? Art, string[] Lines, int Delay);
    internal sealed record Script(Dictionary<string, string> Lines, Dictionary<string, Page[]> Pages);
    private static readonly Lazy<Script> script = new(Load);
    private static readonly Lazy<ReadHistory> history = new(() => new ReadHistory(ProfileDirectory()));
    [ThreadStatic] private static Passage? passage;

    public static string Asset(string filename) => GameContentPath.For(filename);

    // 연속 즉시 출력에서만 모은다. 선택지나 타자 연출이 나오기 전에 화면과 이력을 함께 확정한다.
    internal sealed class Passage : IDisposable
    {
        private readonly Passage? previous;
        private readonly StringBuilder text = new();
        private readonly HashSet<string> newKeys = new(StringComparer.Ordinal);

        internal Passage()
        {
            previous = passage;
            previous?.Flush();
            passage = this;
        }

        internal bool Contains(string key) => newKeys.Contains(key);

        internal void Append(string line, string? newKey)
        {
            text.Append(line).Append(Console.Out.NewLine);
            if (newKey != null) newKeys.Add(newKey);
        }

        internal void Flush()
        {
            if (text.Length == 0) return;
            Console.Write(text.ToString());
            text.Clear();
            history.Value.RememberAll(newKeys);
            newKeys.Clear();
        }

        public void Dispose()
        {
            try { Flush(); }
            finally { passage = previous; }
        }
    }

    internal static Passage BeginPassage() => new();

    private static Script Load()
    {
        using var file = GameContentPath.Open(Asset("dialogue.ko.json"));
        using var document = JsonDocument.Parse(file);
        foreach (string table in new[] { "lines", "pages" })
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in document.RootElement.GetProperty(table).EnumerateObject())
                if (!seen.Add(item.Name)) throw new InvalidDataException($"dialogue.ko.json 중복 ID '{item.Name}'");
        }
        var data = document.RootElement.Deserialize<Script>(new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (data?.Lines == null || data.Pages == null || data.Lines.Any(pair => pair.Value == null) ||
            data.Pages.Any(group => group.Value == null || group.Value.Length == 0 ||
                group.Value.Any(page => page?.Lines == null || page.Lines.Any(line => !data.Lines.ContainsKey(line)))))
            throw new InvalidDataException("dialogue.ko.json의 대사 또는 장면 참조를 확인하세요.");
        return data;
    }

    internal static void Validate()
    {
        var data = script.Value;
        foreach (string group in new[] { "origin.gladiator", "origin.hunter", "origin.assassin",
            "decree.army", "decree.crown", "settlement.arrival", "settlement.armyArrival" })
            if (!data.Pages.ContainsKey(group)) throw new InvalidDataException($"dialogue.ko.json에 장면 '{group}'이 없습니다.");
        CatalogChecks.Validate();
    }

    public static string Text(string id) => script.Value.Lines.TryGetValue(id, out var text) ? text :
        throw new InvalidDataException($"dialogue.ko.json에 대사 '{id}'가 없습니다.");

    internal static string ProfileDirectory()
    {
        string? directory = Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
        return string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TeamRpg", "IntoTheAbyss")
            : Path.GetFullPath(directory);
    }

    // Include the source template so an edited passage is fresh even if its stable ID stays the same.
    // Player names, transaction values and other substitutions do not create new read entries.
    internal static string ReadKey(string id, string template, int revision) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{id}\0{revision}\0{template}")));

    internal static bool WasShown(string id, string text) => history.Value.Contains(ReadKey(id, text, 1));

    internal static bool HasEncounter(string key) => history.Value.Contains(ReadKey("battle", key, 1));
    internal static void RememberEncounter(string key) => history.Value.Remember(ReadKey("battle", key, 1));

    public static void Say(string id, int delay = 30, params object[] args)
    {
        var template = Text(id);
        var rendered = args.Length == 0 ? template : string.Format(template, args);
        bool expand = false;
        Render(id, template, rendered, delay, 1, ref expand);
    }

    public static bool Show(string id, string text, int delay = 0, int revision = 1)
    {
        bool expand = false;
        return Render(id, text, text, delay, revision, ref expand);
    }

    private static bool Render(string id, string template, string text, double delay, int revision, ref bool expand)
    {
        string key = ReadKey(id, template, revision);
        bool fresh = !history.Value.Contains(key) && passage?.Contains(key) != true;
        delay = Math.Min(delay, Math.Min(10, 450.0 / Math.Max(text.Length, 1)));
        delay = PlaySettings.Current.TextSpeed switch { 1 => delay / 3, 2 => 0, _ => delay };
        if (fresh && !expand && !Program.FastText && delay > 0 && !Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            passage?.Flush();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int written = 0;
            while (written < text.Length)
            {
                if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Spacebar)
                {
                    expand = true;
                    Console.Write(text[written..]);
                    break;
                }
                int visible = Math.Min(text.Length, 1 + (int)(clock.Elapsed.TotalMilliseconds / delay));
                Console.Out.Write(text.AsSpan(written, visible - written));
                written = visible;
                if (written < text.Length) Thread.Sleep(10);
            }
            Console.WriteLine();
        }
        else if (passage != null)
        {
            passage.Append(text, fresh ? key : null);
            return fresh;
        }
        else Console.WriteLine(text);
        if (fresh) history.Value.Remember(key);
        return fresh;
    }

    public static void Play(string group)
    {
        if (!script.Value.Pages.TryGetValue(group, out var pages))
            throw new InvalidDataException($"dialogue.ko.json에 장면 '{group}'이 없습니다.");
        foreach (var page in pages)
        {
            if (page.Title.Length > 0) Console.WriteLine($"\n━━ {page.Title} ━━");
            if (!string.IsNullOrEmpty(page.Art)) Screen.Art(page.Art);
            bool expand = false;
            bool fresh = false;
            int characters = page.Lines.Sum(id => Text(id).Length);
            double delay = Math.Min(page.Delay, 1200.0 / Math.Max(characters, 1));
            using (BeginPassage())
            {
                foreach (var line in page.Lines)
                {
                    var text = Text(line);
                    fresh |= Render(line, text, text, delay, 1, ref expand);
                }
            }
            if (fresh && page.Title.Length > 0)
            {
                Console.WriteLine("\n계속하려면 아무 키나 누르세요...");
                Console.ReadKey(true);
            }
        }
    }
}

internal sealed class ReadHistory
{
    private readonly string path;
    private readonly HashSet<string> keys = new(StringComparer.Ordinal);
    private readonly HashSet<string> pending = new(StringComparer.Ordinal);

    public ReadHistory(string directory)
    {
        path = Path.Combine(Path.GetFullPath(directory), "read-lines.v1");
        try
        {
            if (File.Exists(path))
                foreach (var key in File.ReadLines(path))
                    if (key.Length == 64 && key.All(Uri.IsHexDigit)) keys.Add(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public bool Contains(string key) => keys.Contains(key);

    public void Remember(string key) => RememberAll([key]);

    internal void RememberAll(IEnumerable<string> completed)
    {
        foreach (var key in completed)
            if (keys.Add(key)) pending.Add(key);
        if (pending.Count == 0) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
            {
                // 중단된 마지막 행 뒤에 새 키가 붙지 않도록 레코드 경계를 복구한다.
                if (stream.Length != 0)
                {
                    stream.Seek(-1, SeekOrigin.End);
                    if (stream.ReadByte() != '\n') stream.WriteByte((byte)'\n');
                }
                stream.Write(Encoding.ASCII.GetBytes(string.Join('\n', pending) + "\n"));
            }
            pending.Clear();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unavailable reading history only affects playback speed. Campaign saves are independent.
        }
    }
}
