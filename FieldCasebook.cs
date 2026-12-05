using System.Text.Json;

namespace TeamRpg;

internal sealed record Witness(string Label, string Testimony);
internal sealed record Verdict(string Label, string Outcome, string Echo);
internal sealed record FieldCase(string Id, string Title, int OpeningStage, string Opening,
    Witness[] Witnesses, Verdict[] Verdicts);

internal sealed class FieldCasebook
{
    private readonly Dictionary<string, Verdict> decisions = new();

    private static readonly Lazy<FieldCase[]> catalogue = new(Load);
    public IReadOnlyList<FieldCase> Cases => catalogue.Value;

    private static FieldCase[] Load()
    {
        using var file = GameContentPath.Open(Dialogue.Asset("fieldCases.ko.json"));
        var data = JsonSerializer.Deserialize<FieldCase[]>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (data == null || data.Length == 0 || data.Any(c => string.IsNullOrWhiteSpace(c.Id) ||
            c.Witnesses?.Length != 2 || c.Verdicts?.Length != 2) || data.Select(c => c.Id).Distinct().Count() != data.Length)
            throw new InvalidDataException("fieldCases.ko.json 사건 ID, 증언 또는 결말을 확인하세요.");
        return data;
    }

    public int ClosedCount => decisions.Count;
    public Verdict? GetVerdict(string id) => decisions.GetValueOrDefault(id);

    public Dictionary<string, int> Export() => Cases
        .Where(entry => decisions.ContainsKey(entry.Id))
        .ToDictionary(entry => entry.Id, entry => Array.IndexOf(entry.Verdicts, decisions[entry.Id]));

    public void Restore(IReadOnlyDictionary<string, int> saved, CampaignStage stage)
    {
        var restored = new Dictionary<string, Verdict>();
        foreach (var (id, choice) in saved)
        {
            var entry = Cases.FirstOrDefault(c => c.Id == id);
            if (entry == null || (int)stage < entry.OpeningStage || choice < 0 || choice >= entry.Verdicts.Length)
                throw new InvalidDataException("사건 수첩의 판결을 확인할 수 없습니다.");
            restored.Add(id, entry.Verdicts[choice]);
        }
        decisions.Clear();
        foreach (var decision in restored)
            decisions.Add(decision.Key, decision.Value);
    }

    public bool Conclude(string id, int currentStage, int choice)
    {
        var entry = Cases.FirstOrDefault(c => c.Id == id);
        if (entry == null || currentStage < entry.OpeningStage || choice < 0 || choice >= entry.Verdicts.Length)
            return false;
        return decisions.TryAdd(id, entry.Verdicts[choice]);
    }
}
