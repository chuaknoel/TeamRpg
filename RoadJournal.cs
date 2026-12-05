using System.Text.Json;
using System.Text.Json.Serialization;

namespace TeamRpg;

public sealed record RoadVisit([property: JsonRequired] string Event, [property: JsonRequired] string? Choice)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? HelpedIn { get; init; }
}
internal sealed record RoadOption(string Id, string Label, string Result, string Echo, string? Gear);
internal sealed record RoadScene(string Id, string Title, string Resident, int FromChapter, string Intro,
    RoadOption[] Options, RoadVisit? Requires);

internal static class RoadCatalog
{
    private static readonly Lazy<Dictionary<string,RoadScene>> scenes = new(Load);
    internal static IReadOnlyDictionary<string,RoadScene> All => scenes.Value;

    private static Dictionary<string,RoadScene> Load()
    {
        using var stream = GameContentPath.Open(Dialogue.Asset("road-meetings.ko.json"));
        var rows = JsonSerializer.Deserialize<RoadScene[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var result = new Dictionary<string,RoadScene>(StringComparer.Ordinal);
        if (rows is not { Length: > 0 }) throw new InvalidDataException("길에서 만날 일이 없습니다.");
        int lastChapter = SeasonCatalog.Load().Keys.Max();
        foreach (var scene in rows)
        {
            if (scene == null || string.IsNullOrWhiteSpace(scene.Id) || !result.TryAdd(scene.Id, scene) ||
                string.IsNullOrWhiteSpace(scene.Title) || string.IsNullOrWhiteSpace(scene.Intro) ||
                scene.FromChapter < 4 || scene.FromChapter > lastChapter || !TownVoices.Available(scene.Resident, scene.FromChapter - 1) ||
                scene.Options is not { Length: >= 2 })
                throw new InvalidDataException($"길에서 만난 일의 제목·등장 시점·주민을 확인하세요 · {scene?.Id}");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var option in scene.Options)
                if (option == null || string.IsNullOrWhiteSpace(option.Id) || !ids.Add(option.Id) ||
                    string.IsNullOrWhiteSpace(option.Label) || string.IsNullOrWhiteSpace(option.Result) ||
                    string.IsNullOrWhiteSpace(option.Echo) || option.Gear is not (null or "weapon" or "armor"))
                    throw new InvalidDataException($"길에서 만난 일의 선택과 후일담을 확인하세요 · {scene.Id}");
            if (scene.Options.Count(o => o.Gear == null) < 2)
                throw new InvalidDataException($"장비 없이 고를 수 있는 행동이 둘 이상 필요합니다 · {scene.Id}");
        }
        foreach (var scene in rows)
            if (scene.Requires is {} r && (string.IsNullOrWhiteSpace(r.Event) || !result.TryGetValue(r.Event, out var prior) ||
                prior.FromChapter >= scene.FromChapter || !prior.Options.Any(o => o.Id == r.Choice)))
                throw new InvalidDataException($"앞선 장에서 가능한 선택을 선행 조건으로 지정하세요 · {scene.Id}");
        return result;
    }
}

internal sealed class RoadJournal
{
    private readonly SortedDictionary<int,RoadVisit> visits;

    internal RoadJournal(Dictionary<int,RoadVisit>? saved = null) =>
        visits = saved == null ? new() : new(saved);
    internal IReadOnlyDictionary<int,RoadVisit> Entries => visits;
    internal Dictionary<int,RoadVisit>? Snapshot => visits.Count == 0 ? null : new(visits);

    internal static void Validate(Dictionary<int,RoadVisit>? saved, int chapterThreeStep, int current)
    {
        if (saved == null) return;
        if (chapterThreeStep != 4 || saved.Count == 0) throw new InvalidDataException("길에서 만난 일의 진행 시점이 맞지 않습니다.");
        var prior = new Dictionary<string,RoadVisit>(StringComparer.Ordinal);
        bool pending = false;
        int lastHelp = 0;
        foreach (var (chapter, visit) in saved.OrderBy(p => p.Key))
        {
            if (pending || chapter > current || chapter <= lastHelp || visit == null ||
                visit.HelpedIn is int helped && (visit.Choice == null || helped < chapter || helped > current) || string.IsNullOrWhiteSpace(visit.Event) ||
                !RoadCatalog.All.TryGetValue(visit.Event, out var scene) || chapter < scene.FromChapter ||
                scene.Requires is {} condition && (!prior.TryGetValue(condition.Event, out var earlier) ||
                    earlier.Choice != condition.Choice || earlier.HelpedIn >= chapter) ||
                !prior.TryAdd(visit.Event, visit) || visit.Choice != null && !scene.Options.Any(o => o.Id == visit.Choice))
                throw new InvalidDataException($"길에서 만난 일의 장·선택·선행 기록을 확인하세요 · {chapter}");
            pending = visit.Choice == null;
            lastHelp = visit.HelpedIn ?? chapter;
        }
    }

    private IEnumerable<RoadScene> Eligible(int chapter) => RoadCatalog.All.Values.Where(s =>
        s.FromChapter <= chapter && !visits.Values.Any(v => v.Event == s.Id) &&
        (s.Requires == null || visits.Any(v => (v.Value.HelpedIn ?? v.Key) < chapter && v.Value.Event == s.Requires.Event && v.Value.Choice == s.Requires.Choice)));

    // An unfinished visit stays at its original chapter even if the story advances.
    private int VisitChapter(int current)
    {
        var last = visits.LastOrDefault();
        return last.Value != null && (last.Value.Choice == null || last.Value.HelpedIn == current) ? last.Key : current;
    }

    internal string? Hint(int chapter)
    {
        if (visits.TryGetValue(VisitChapter(chapter), out var visit))
            return (visit.Choice == null ? "이어 보기 · " : "돌아보기 · ") + RoadCatalog.All[visit.Event].Title;
        if (!Eligible(chapter).Any()) return null;
        return visits.Count == 0 ? "주민을 돕는 선택 · 지금 들르거나 나중에" : "들러 보기";
    }

    private bool SaveVisit(int chapter, RoadVisit next, Func<bool> save)
    {
        visits.TryGetValue(chapter, out var old);
        visits[chapter] = next;
        bool committed = false;
        try { return committed = save(); }
        finally
        {
            if (!committed)
            {
                if (old == null) visits.Remove(chapter);
                else visits[chapter] = old;
            }
        }
    }

    internal void Open(int current, Player player, Func<bool> save)
    {
        int chapter = VisitChapter(current);
        bool firstOffer = !visits.TryGetValue(chapter, out var stored);
        RoadVisit visit;
        if (firstOffer)
        {
            var eligible = Eligible(chapter).ToArray();
            var followups = eligible.Where(s => s.Requires != null).ToArray();
            var pool = followups.Length > 0 ? followups : eligible;
            if (pool.Length == 0) return;
            visit = new RoadVisit(pool[Random.Shared.Next(pool.Length)].Id, null);
            if (!SaveVisit(chapter, visit, save)) return;
        }
        else visit = stored!;
        var scene = RoadCatalog.All[visit.Event];
        Console.WriteLine($"[길에서 만난 일 · {scene.Title}] {TownVoices.NameOf(scene.Resident)}");
        if (visit.Choice != null)
        {
            var chosen = scene.Options.First(o => o.Id == visit.Choice);
            Console.WriteLine($"내가 고른 행동 · {chosen.Label}");
            Console.WriteLine(chosen.Result);
            return;
        }
        string introKey = $"road.{scene.Id}.intro";
        if (firstOffer || !Dialogue.WasShown(introKey, scene.Intro)) Dialogue.Show(introKey, scene.Intro);
        else Console.WriteLine("보던 상황 · V. 상황 설명 다시 보기");
        var options = scene.Options.Where(o => o.Gear == null ||
            (o.Gear == "armor" ? player.equippedArmor != null : player.equippedWeapon != null)).ToArray();
        for (int i = 0; i < options.Length; i++)
        {
            string gear = options[i].Gear switch { "armor" => " [착용 방어구]", "weapon" => " [착용 무기]", _ => "" };
            Console.WriteLine($"{i+1}. {options[i].Label}{gear}");
        }
        Console.WriteLine("0. 현장으로 (Esc) · 나중에 같은 일을 이어 갈 수 있다.");
        while (true)
        {
            Console.Write("선택: ");
            string? input = Screen.ReadChoice(escapeAsBack: true)?.Trim();
            if (input == null || input == "0") return;
            if (string.Equals(input, "v", StringComparison.OrdinalIgnoreCase))
            { Console.WriteLine(scene.Intro); continue; }
            if (!int.TryParse(input, out int number) || number < 1 || number > options.Length)
            { Console.WriteLine("표시된 행동 번호를 입력하세요."); continue; }
            var option = options[number - 1];
            var resolved = visit with { Choice = option.Id, HelpedIn = current > chapter ? current : null };
            if (SaveVisit(chapter, resolved, save))
            {
                Console.WriteLine(option.Result);
                if (RoadRequests.For(resolved) is {} q)
                {
                    string when = current == SeasonCatalog.Load().Keys.Max() ? "본편을 마치면" : "다음 장에서";
                    Console.WriteLine($"{when} · {TownVoices.NameOf(q.Issuer)}의 부탁 〈{q.Title}〉 (R)");
                }
            }
            return;
        }
    }

    internal void Recall(string resident) => Memories(resident, replay: true);

    internal bool Memories(string resident, bool replay = false)
    {
        bool available = false;
        using var passage = Dialogue.BeginPassage();
        foreach (var visit in visits.Values)
        {
            var scene = RoadCatalog.All[visit.Event];
            if (scene.Resident != resident || visit.Choice == null) continue;
            available = true;
            string line = scene.Options.First(o => o.Id == visit.Choice).Echo;
            string key = $"road.{scene.Id}.{visit.Choice}.echo";
            if (replay || !Dialogue.WasShown(key, line)) Dialogue.Show(key, line);
        }
        return available;
    }
}
