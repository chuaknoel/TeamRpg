using System.Text.Json;

namespace TeamRpg;

internal sealed class DispatchRegistry
{
    private readonly string passPath;
    private readonly Dictionary<string, string> lines;
    internal SaveStore DispatchSlot { get; }
    internal bool HasPass => File.Exists(passPath);

    internal DispatchRegistry(SaveStore primary)
    {
        string root = Path.GetDirectoryName(primary.FilePath)!;
        passPath = Path.Combine(root, "dispatch.pass");
        DispatchSlot = new SaveStore(Path.Combine(root, "dispatch"));
        using var file = GameContentPath.Open(GameContentPath.For("dispatch.ko.json"));
        lines = JsonSerializer.Deserialize<Dictionary<string, string>>(file)
            ?? throw new InvalidDataException("dispatch.ko.json · 빈 등록소 원고입니다.");
        foreach (string key in new[]{"box","puzzle","wrong","found","sign","saved","return","invalid","passMenu"})
            if (!lines.TryGetValue(key, out var text) || string.IsNullOrWhiteSpace(text))
                throw new InvalidDataException($"dispatch.ko.json · {key} 대사가 없습니다.");
    }

    private string ReadChoice(string text, params string[] options)
    {
        Console.WriteLine(lines[text]);
        while (true)
        {
            string input = Screen.ReadChoice() ?? throw new EndOfStreamException();
            if (options.Contains(input)) return input;
            Console.WriteLine(lines["invalid"]);
        }
    }

    internal bool Inspect()
    {
        if (ReadChoice("box", "0", "1") == "0") return false;
        while (true)
        {
            string tag = ReadChoice("puzzle", "0", "1", "2");
            if (tag == "0") return false;
            if (tag == "2") break;
            Console.WriteLine(lines["wrong"]);
        }
        Console.WriteLine(lines["found"]);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(passPath)!);
            // The presence of the pass is the whole unlock. Concurrent discoveries are idempotent.
            using var pass = new FileStream(passPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
            Console.WriteLine(lines["saved"]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"파견장 보관 실패 · {e.Message}");
        }
        return true;
    }

    internal bool Sign() => ReadChoice("sign", "0", "1") == "1";
    internal void ShowPass() => Console.WriteLine(lines["passMenu"]);
}
