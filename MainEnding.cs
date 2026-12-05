using System.Text.Json;

namespace TeamRpg;

internal static class MainEnding
{
    internal sealed record Variant(string Title, string Recap);
    private sealed record Script(int Chapter, string LegacyFact, Dictionary<string, Variant> Variants, string[] Credits);
    private static readonly Lazy<Script> script = new(Load);

    private static Script Load()
    {
        using var input = GameContentPath.Open(GameContentPath.For("ending.ko.json"));
        var text = JsonSerializer.Deserialize<Script>(input, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var chapters = SeasonCatalog.Load();
        if (text == null || text.Chapter != chapters.Keys.Max() || string.IsNullOrWhiteSpace(text.LegacyFact) ||
            !chapters[text.Chapter].Facts.TryGetValue(text.LegacyFact, out var legacies) ||
            text.Variants == null || !legacies.ToHashSet().SetEquals(text.Variants.Keys) ||
            text.Variants.Values.Any(v => v == null || string.IsNullOrWhiteSpace(v.Title) || string.IsNullOrWhiteSpace(v.Recap)) ||
            text.Credits == null || text.Credits.Length == 0 || text.Credits.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("ending.ko.json · 마지막 장의 보관처, 결말 제목과 크레디트를 확인하세요.");
        return text;
    }

    internal static void Validate() => _ = script.Value;

    internal static Variant? For(SeasonState? state)
    {
        if (state == null || state.Chapter != script.Value.Chapter) return null;
        var book = SeasonCatalog.Load()[state.Chapter];
        return state.Node == book.End && state.Facts.GetValueOrDefault($"c{state.Chapter}.done") == "yes" &&
               state.Facts.TryGetValue(script.Value.LegacyFact, out var legacy)
            ? script.Value.Variants.GetValueOrDefault(legacy) : null;
    }

    internal static void Show(SeasonState state, Dictionary<string,string> facts, Action<string,string> speak)
    {
        if (For(state) is not {} ending) return;
        var book = SeasonCatalog.Load()[state.Chapter];
        string legacy = state.Facts[script.Value.LegacyFact];
        speak($"ending.{legacy}.title", $"[본편 결말 · {ending.Title}]");
        SeasonConsole.Speak(book.Nodes[book.End].Lines, $"season.{book.Number}.{book.End}", facts, speak);
        speak($"ending.{legacy}.recap", ending.Recap);
        speak("ending.credits", "[크레디트]");
        for (int i = 0; i < script.Value.Credits.Length; i++)
            speak($"ending.credits.{i}", script.Value.Credits[i]);
    }
}
