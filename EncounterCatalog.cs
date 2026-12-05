using System.Text.Json;

namespace TeamRpg;

public sealed class EncounterCatalog
{
    public sealed record Species(string Id, string Name, string? Stats = null);
    public sealed record Entry(string Species, int Weight);
    public sealed record RollRange(int Min, int Max)
    {
        internal void Check(string name, int floor, int ceiling)
        {
            if (Min < floor || Max < Min || Max > ceiling)
                throw new InvalidDataException($"monsters.json · {name} 범위 [{Min}, {Max}]를 확인하세요.");
        }
        internal int Roll(Random random) => random.Next(Min, Max + 1);
    }
    public sealed record StatTable(string Id, RollRange Hp, RollRange Mp, RollRange Attack, RollRange Defense, RollRange Gold);
    public sealed record SupportRule(Dictionary<string,string> When, string Effect, string Text, int Reduction = 0)
    {
        internal bool Applies(IReadOnlyDictionary<string,string>? facts) =>
            facts != null && When.All(pair => facts.TryGetValue(pair.Key, out var value) && value == pair.Value);
    }
    public sealed record Forecast(string Tell, string Response, string Counter, string Hit, int Power,
        Dictionary<string,string>? Shelter, string? Sheltered, string? Support = null)
    {
        internal SupportRule[] Rules { get; set; } = [];

        public bool IsSheltered(IReadOnlyDictionary<string,string>? facts) =>
            Shelter is { Count: > 0 } && facts != null &&
            Shelter.All(pair => facts.TryGetValue(pair.Key, out var value) && value == pair.Value);

        public SupportRule? FirstSupport(string effect, IReadOnlyDictionary<string,string>? facts) =>
            Rules.FirstOrDefault(rule => rule.Effect == effect && rule.Applies(facts));

        public void Resolve(Player player, bool responded, IReadOnlyDictionary<string,string>? facts)
        {
            if (responded) Console.WriteLine(Counter);
            else if (IsSheltered(facts)) Console.WriteLine(Sheltered);
            else if (FirstSupport("shield", facts) is { } shield) Console.WriteLine(shield.Text);
            else
            {
                var reduction = FirstSupport("reduce", facts);
                if (reduction != null) Console.WriteLine(reduction.Text);
                Console.WriteLine(Hit);
                player.TakeDamage(Math.Max(1, Power - (reduction?.Reduction ?? 0)));
            }
        }

        internal void Validate(string id)
        {
            if (new[] { Tell, Response, Counter, Hit }.Any(string.IsNullOrWhiteSpace) || Power < 1 || Power > 10000 ||
                Shelter != null && (Shelter.Count == 0 || string.IsNullOrWhiteSpace(Sheltered) ||
                    Shelter.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value))))
                throw Invalid(id + ".forecast");
        }
    }
    public sealed record Encounter(string Id, string Stats, RollRange Count, Entry[] Pool,
        Forecast? Forecast = null, Forecast? NextForecast = null);
    private sealed record CatalogFile(Species[] Species, StatTable[] Stats, Encounter[] Encounters,
        Dictionary<string,SupportRule[]>? Support = null);
    private readonly Dictionary<string, Species> species;
    private readonly Dictionary<string, StatTable> tables;
    private readonly Dictionary<string, Encounter> encounters;

    private EncounterCatalog(CatalogFile data)
    {
        species = Index(data.Species, s => s.Id, "species");
        tables = Index(data.Stats, s => s.Id, "stats");
        encounters = Index(data.Encounters, e => e.Id, "encounters");
        foreach (var s in species.Values)
            if (string.IsNullOrWhiteSpace(s.Name) || s.Stats != null && !tables.ContainsKey(s.Stats))
                throw Invalid(s.Id);
        foreach (var t in tables.Values)
        {
            CheckRange(t.Hp, t.Id + ".hp", 1, 1000000);
            CheckRange(t.Mp, t.Id + ".mp", 0, 1000000);
            CheckRange(t.Attack, t.Id + ".attack", 0, 1000000);
            CheckRange(t.Defense, t.Id + ".defense", 0, 1000000);
            CheckRange(t.Gold, t.Id + ".gold", 0, 1000000);
        }
        foreach (var e in encounters.Values)
        {
            CheckRange(e.Count, e.Id + ".count", 1, 12);
            if (e.NextForecast != null && e.Forecast == null) throw Invalid(e.Id + ".nextForecast");
            foreach (var forecast in new[] { e.Forecast, e.NextForecast })
            {
                forecast?.Validate(e.Id);
                if (forecast?.Support is not string group) continue;
                if (data.Support == null || !data.Support.TryGetValue(group, out var rules) || rules is not { Length: > 0 } ||
                    rules.Any(r => r == null || r.When is not { Count: > 0 } || string.IsNullOrWhiteSpace(r.Text) ||
                        r.When.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value)) ||
                        r.Effect is not ("preview" or "reduce" or "shield") ||
                        (r.Effect == "reduce" ? r.Reduction is < 1 or > 9999 : r.Reduction != 0)))
                    throw Invalid(e.Id + ".support." + group);
                forecast.Rules = rules;
            }
            if (e.Stats == null || !tables.ContainsKey(e.Stats) || e.Pool == null || e.Pool.Length == 0)
                throw Invalid(e.Id);
            var members = new HashSet<string>(StringComparer.Ordinal);
            long totalWeight = 0;
            foreach (var entry in e.Pool)
            {
                if (entry?.Species == null || !species.ContainsKey(entry.Species) || !members.Add(entry.Species) || entry.Weight <= 0)
                    throw Invalid(e.Id + "." + entry?.Species);
                totalWeight += entry.Weight;
            }
            if (totalWeight > int.MaxValue) throw Invalid(e.Id + ".weight");
        }
        foreach (string required in new[] { "easy", "normal", "hard", "recordEcho" })
            if (!encounters.ContainsKey(required)) throw Invalid(required);
    }

    private static InvalidDataException Invalid(string? id) =>
        new($"monsters.json · '{id}' 항목의 ID, 값 또는 참조를 확인하세요.");

    private static void CheckRange(RollRange? range, string id, int floor, int ceiling)
    {
        if (range == null) throw Invalid(id);
        range.Check(id, floor, ceiling);
    }

    private static Dictionary<string, T> Index<T>(T[]? entries, Func<T, string> idOf, string section) where T : class
    {
        if (entries == null || entries.Length == 0) throw Invalid(section);
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            string? id = entry == null ? null : idOf(entry);
            if (string.IsNullOrWhiteSpace(id) || !result.TryAdd(id, entry!)) throw Invalid(section + "." + id);
        }
        return result;
    }

    public static EncounterCatalog Load(string path)
    {
        using var file = File.OpenRead(path);
        return Read(file);
    }

    internal static EncounterCatalog LoadShipped()
    {
        using var file = GameContentPath.Open(GameContentPath.For("monsters.json"));
        return Read(file);
    }

    private static EncounterCatalog Read(Stream file)
    {
        try
        {
            var data = JsonSerializer.Deserialize<CatalogFile>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            return new EncounterCatalog(data ?? throw Invalid("root"));
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"monsters.json · {e.Path} · {e.Message}", e);
        }
    }

    public Forecast? ForecastFor(string id) => encounters.TryGetValue(id, out var encounter) ? encounter.Forecast : null;
    internal bool HasEncounter(string id) => encounters.ContainsKey(id);
    public Forecast? NextForecastFor(string id) => encounters.TryGetValue(id, out var encounter) ? encounter.NextForecast : null;

    public List<Monster> Roll(string id, Random random)
    {
        if (!encounters.TryGetValue(id, out var encounter)) throw Invalid(id);
        int count = encounter.Count.Roll(random);
        int totalWeight = encounter.Pool.Sum(entry => entry.Weight);
        var result = new List<Monster>(count);
        for (int i = 0; i < count; i++)
        {
            int draw = random.Next(totalWeight);
            var selected = encounter.Pool[0];
            foreach (var entry in encounter.Pool)
            {
                if (draw < entry.Weight) { selected = entry; break; }
                draw -= entry.Weight;
            }
            var creature = species[selected.Species];
            var stats = tables[creature.Stats ?? encounter.Stats];
            result.Add(new Monster(creature.Name, stats.Hp.Roll(random), stats.Mp.Roll(random),
                stats.Attack.Roll(random), stats.Defense.Roll(random), stats.Gold.Roll(random)));
        }
        return result;
    }
}
