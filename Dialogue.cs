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

    public static string Asset(string filename)
    {
        string root = Path.GetDirectoryName(typeof(Dialogue).Assembly.Location) ?? AppContext.BaseDirectory;
        return Path.Combine(root, "Content", filename);
    }

    private static Script Load()
    {
        using var file = File.OpenRead(Asset("dialogue.ko.json"));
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

    private static bool Render(string id, string template, string text, int delay, int revision, ref bool expand)
    {
        string key = ReadKey(id, template, revision);
        bool fresh = !history.Value.Contains(key);
        delay = PlaySettings.Current.TextSpeed switch { 1 => Math.Max(0, delay / 3), 2 => 0, _ => delay };
        if (fresh && !expand && !Program.FastText && delay > 0 && !Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.Spacebar)
                {
                    expand = true;
                    Console.Write(text[i..]);
                    break;
                }
                Console.Write(text[i]);
                Thread.Sleep(delay);
            }
            Console.WriteLine();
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
            foreach (var line in page.Lines)
            {
                var text = Text(line);
                fresh |= Render(line, text, text, page.Delay, 1, ref expand);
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

    public ReadHistory(string directory)
    {
        path = Path.Combine(directory, "read-lines.v1");
        try
        {
            if (File.Exists(path))
                foreach (var key in File.ReadLines(path))
                    if (key.Length == 64 && key.All(Uri.IsHexDigit)) keys.Add(key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public bool Contains(string key) => keys.Contains(key);

    public void Remember(string key)
    {
        if (!keys.Add(key)) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read);
            stream.Write(Encoding.ASCII.GetBytes(key + "\n"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An unavailable reading history only affects playback speed. Campaign saves are independent.
        }
    }
}
