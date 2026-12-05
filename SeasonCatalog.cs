using System.Text.Json;

namespace TeamRpg;

internal abstract class SeasonCondition
{
    public Dictionary<string,string> When { get; init; } = new();
    public Dictionary<string,string> Unless { get; init; } = new();
    internal bool Matches(IReadOnlyDictionary<string,string> facts) =>
        When.All(p => facts.TryGetValue(p.Key, out var v) && v == p.Value) &&
        !Unless.Any(p => facts.TryGetValue(p.Key, out var v) && (v == p.Value || p.Value == "*"));
}

internal sealed class SeasonLine : SeasonCondition
{
    public required string Text { get; init; }
}

internal sealed class SeasonChoice : SeasonCondition
{
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string To { get; init; }
    public string? Preview { get; init; }
    public Dictionary<string,string> Set { get; init; } = new();
    public string? Battle { get; init; }
    public SeasonLine[] Result { get; init; } = [];
}

internal sealed record SeasonNode(string Title, string Goal, SeasonLine[] Lines, SeasonChoice[] Choices);
internal sealed record SeasonReview(string Body, SeasonLine[] Details);
internal sealed record SeasonBook(int Number, string Title, string Start, string End,
    Dictionary<string,string[]> Facts, Dictionary<string,SeasonNode> Nodes)
{
    public SeasonLine[] Notes { get; init; } = [];
    public SeasonReview? Review { get; init; }
    public string[] CompletionFacts { get; init; } = [];
}

internal static class SeasonCatalog
{
    private sealed record Fact(int Chapter, HashSet<string> Values);
    private sealed record Definitions(IReadOnlyDictionary<int,SeasonBook> Books, Dictionary<string,Fact> Facts);
    private static readonly Lazy<Definitions> definitions = new(Read);
    public static IReadOnlyDictionary<int,SeasonBook> Load() => definitions.Value.Books;

    internal static bool AcceptsFacts(SeasonState state)
    {
        var index = definitions.Value.Facts;
        foreach (var (key, value) in state.Facts)
            if (!index.TryGetValue(key, out var fact) || fact.Chapter > state.Chapter || !fact.Values.Contains(value))
                return false;
        return true;
    }

    private static Definitions Read()
    {
        var books = new SortedDictionary<int,SeasonBook>();
        var facts = new Dictionary<string,Fact>(StringComparer.Ordinal);
        string directory = GameContentPath.For("season");
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        foreach (var file in GameContentPath.Files(directory, "ch*.ko.json").Order())
        {
            try
            {
                using var stream = GameContentPath.Open(file);
                using var document = JsonDocument.Parse(stream);
                RejectDuplicateKeys(document.RootElement);
                var book = document.RootElement.Deserialize<SeasonBook>(options);
                if (book == null || string.IsNullOrWhiteSpace(book.Title) || book.Facts == null ||
                    book.Nodes == null || !book.Nodes.ContainsKey(book.Start) || !book.Nodes.ContainsKey(book.End) ||
                    !book.Facts.ContainsKey($"c{book.Number}.done") || !books.TryAdd(book.Number, book) ||
                    book.Facts.Any(p => !p.Key.StartsWith($"c{book.Number}.", StringComparison.Ordinal) ||
                        p.Value == null || p.Value.Length == 0 || p.Value.Any(string.IsNullOrWhiteSpace) ||
                        p.Value.Distinct().Count() != p.Value.Length))
                    throw new InvalidDataException("장 번호·시작·종결 현장·기록 정의를 확인하세요.");
                foreach (var (key, values) in book.Facts)
                    facts.Add(key, new Fact(book.Number, values.ToHashSet(StringComparer.Ordinal)));
                if (book.CompletionFacts == null || book.CompletionFacts.Any(key => !book.Facts.ContainsKey(key)))
                    throw new InvalidDataException("종결에 필요한 기록 키를 확인하세요.");
                if (book.Notes == null || book.Notes.Any(l => string.IsNullOrWhiteSpace(l?.Text) ||
                    l.When == null || l.Unless == null || l.When.Any(p => !Known(facts,p.Key,p.Value,false)) ||
                    l.Unless.Any(p => !Known(facts,p.Key,p.Value,true))))
                    throw new InvalidDataException("현장 수첩의 본문 또는 표시 조건을 확인하세요.");
                foreach (var (id, node) in book.Nodes)
                {
                    if (string.IsNullOrWhiteSpace(node?.Title) || string.IsNullOrWhiteSpace(node.Goal) ||
                        node.Lines == null || node.Choices == null || node.Choices.Any(c => c == null) ||
                        node.Choices.Select(c => c.Id).Distinct().Count() != node.Choices.Length)
                        throw new InvalidDataException($"{id} · 장면 또는 선택지 정의가 잘못되었습니다.");
                    foreach (var choice in node.Choices)
                        if (string.IsNullOrWhiteSpace(choice.Id) || string.IsNullOrWhiteSpace(choice.Label) ||
                            choice.Preview != null && string.IsNullOrWhiteSpace(choice.Preview) ||
                            !book.Nodes.ContainsKey(choice.To) || choice.Result == null || choice.Set == null ||
                            choice.Set.Any(p => !book.Facts.TryGetValue(p.Key, out var values) || !values.Contains(p.Value)))
                            throw new InvalidDataException($"{id}/{choice.Id} · 선택 목적지 또는 결과 값이 잘못되었습니다.");
                    if (node.Lines.Concat(node.Choices.SelectMany(c => c.Result)).Any(l => string.IsNullOrWhiteSpace(l?.Text)))
                        throw new InvalidDataException($"{id} · 본문이 비어 있습니다.");
                    foreach (var rule in node.Choices.Cast<SeasonCondition>().Concat(node.Lines)
                        .Concat(node.Choices.SelectMany(c => c.Result)))
                    {
                        if (rule.When == null || rule.Unless == null ||
                            rule.When.Any(p => !Known(facts, p.Key, p.Value, false)) ||
                            rule.Unless.Any(p => !Known(facts, p.Key, p.Value, true)))
                            throw new InvalidDataException($"{id} · 조건의 기록 키나 값이 정의되지 않았습니다.");
                    }
                }
            }
            catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
            {
                throw new InvalidDataException($"{Path.GetFileName(file)} · {e.Message}", e);
            }
        }
        if (books.Count == 0 || !books.Keys.SequenceEqual(Enumerable.Range(4, books.Count)))
            throw new InvalidDataException("4장부터 이어지는 콘텐츠 파일을 확인하세요.");
        return new Definitions(books, facts);
    }

    internal static bool IsConditionDefined(string key, string value, bool allowAny) =>
        Known(definitions.Value.Facts, key, value, allowAny);

    private static bool Known(Dictionary<string,Fact> facts, string key, string value, bool allowAny)
    {
        bool wildcard = allowAny && value == "*";
        return key switch
        {
            "guide" => wildcard || value is "public" or "private" or "family",
            "first" => wildcard || value is "crown" or "family",
            "verdict" => wildcard || value is "public" or "sealed",
            _ => facts.TryGetValue(key, out var definition) && (wildcard || definition.Values.Contains(value))
        };
    }

    private static void RejectDuplicateKeys(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in element.EnumerateObject())
            {
                if (!keys.Add(field.Name)) throw new InvalidDataException($"중복 ID · {field.Name}");
                RejectDuplicateKeys(field.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var child in element.EnumerateArray()) RejectDuplicateKeys(child);
    }
}
