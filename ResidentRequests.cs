using System.Text.Json;

namespace TeamRpg;

internal sealed record RequestRoute(string Id, string Helper, string Label, string Scene, string Action,
    string Prepared, string Delivered, Dictionary<string,string> Echoes);
internal sealed record VillageRequest(string Id, string Title, string Issuer, string Offer, RequestRoute[] Routes);

internal static class RequestCatalog
{
    private static readonly Lazy<Dictionary<string,VillageRequest>> data = new(Load);
    internal static IReadOnlyDictionary<string,VillageRequest> All => data.Value;

    private static bool Empty(params string?[] fields) => fields.Any(string.IsNullOrWhiteSpace);

    private static Dictionary<string,VillageRequest> Load()
    {
        using var file = File.OpenRead(Dialogue.Asset("requests.ko.json"));
        var definitions = JsonSerializer.Deserialize<VillageRequest[]>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (definitions is not { Length: > 0 }) throw new InvalidDataException("requests.ko.json · 주민 부탁이 없습니다.");
        var result = new Dictionary<string,VillageRequest>(StringComparer.Ordinal);
        foreach (var q in definitions)
        {
            if (q == null || Empty(q.Id,q.Title,q.Issuer,q.Offer) || !result.TryAdd(q.Id, q) ||
                !TownVoices.Knows(q.Issuer) || q.Routes is not { Length: >= 2 })
                throw new InvalidDataException($"requests.ko.json · 부탁 정의를 확인하세요 · {q?.Id}");
            var routes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in q.Routes)
            {
                if (r == null || Empty(r.Id,r.Helper,r.Label,r.Scene,r.Action,r.Prepared,r.Delivered) ||
                    !routes.Add(r.Id) || !TownVoices.Knows(r.Helper) || r.Helper == q.Issuer ||
                    r.Echoes == null || !r.Echoes.ContainsKey(q.Issuer) || !r.Echoes.ContainsKey(r.Helper) ||
                    r.Echoes.Any(pair => !TownVoices.Knows(pair.Key) || Empty(pair.Value)))
                    throw new InvalidDataException($"requests.ko.json · {q.Id}/{r?.Id}의 주민·방법·후일담을 확인하세요.");
            }
        }
        return result;
    }
}

internal sealed class RequestJournal
{
    private Dictionary<string,string> entries;
    internal RequestJournal(Dictionary<string,string>? stored = null) =>
        entries = stored == null ? new(StringComparer.Ordinal) : new(stored, StringComparer.Ordinal);

    internal Dictionary<string,string>? Snapshot => entries.Count == 0 ? null : new(entries, StringComparer.Ordinal);
    internal string? Stage(string id) => entries.GetValueOrDefault(id);

    internal static void Validate(Dictionary<string,string>? saved, int completed)
    {
        if (saved == null) return;
        if (saved.Count == 0) throw new InvalidDataException("주민 부탁 기록이 비어 있습니다.");
        foreach (var (id, stage) in saved)
            if (!RequestCatalog.All.TryGetValue(id, out var q) || !ResidentRequests.Available(q, completed) || stage != "accepted" &&
                !q.Routes.Any(r => stage == "ready:" + r.Id || stage == "done:" + r.Id))
                throw new InvalidDataException($"알 수 없는 주민 부탁 또는 방법 · {id}");
    }

    internal bool Advance(VillageRequest q, string? expected, string to, Func<bool> save)
    {
        if (Stage(q.Id) != expected) return false;
        bool allowed = expected == null && to == "accepted" || q.Routes.Any(r =>
            expected == "accepted" && to == "ready:" + r.Id || expected == "ready:" + r.Id && to == "done:" + r.Id);
        if (!allowed) return false;
        entries[q.Id] = to;
        bool committed = false;
        try { return committed = save(); }
        finally
        {
            if (!committed)
            {
                if (expected == null) entries.Remove(q.Id);
                else entries[q.Id] = expected;
            }
        }
    }
}

internal static class ResidentRequests
{
    internal static bool Available(VillageRequest q, int completed) =>
        TownVoices.Available(q.Issuer, completed) && q.Routes.All(r => TownVoices.Available(r.Helper, completed));

    private static string NamesAndActions(VillageRequest q) =>
        string.Join(" / ", q.Routes.Select(r => $"{TownVoices.NameOf(r.Helper)} · {r.Label}"));

    internal static void WriteActive(RequestJournal journal)
    {
        foreach (var q in RequestCatalog.All.Values)
        {
            string? stage = journal.Stage(q.Id);
            if (stage == "accepted") Console.WriteLine($"[진행 중 · {q.Title}] {NamesAndActions(q)}");
            else if (stage?.StartsWith("ready:", StringComparison.Ordinal) == true)
                Console.WriteLine($"[전달할 일 · {q.Title}] {TownVoices.NameOf(q.Issuer)}에게 돌아간다.");
        }
    }

    internal static void Echoes(string person, RequestJournal journal)
    {
        using var passage = Dialogue.BeginPassage();
        foreach (var q in RequestCatalog.All.Values)
        {
            string? stage = journal.Stage(q.Id);
            var route = q.Routes.FirstOrDefault(r => stage == "done:" + r.Id);
            if (route != null && route.Echoes.TryGetValue(person, out var line))
                Dialogue.Show($"request.{q.Id}.{route.Id}.echo.{person}",line);
        }
    }

    private static int Choose(IReadOnlyList<string> labels, string back)
    {
        for (int i = 0; i < labels.Count; i++) Console.WriteLine($"{i+1}. {labels[i]}");
        Console.WriteLine($"0. {back}");
        while (true)
        {
            Console.Write("선택: ");
            string? input = Screen.ReadChoice()?.Trim();
            if (input == null || input == "0") return -1;
            if (int.TryParse(input,out var n) && n >= 1 && n <= labels.Count) return n-1;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    internal static void Open(string person, int completed, RequestJournal journal, Func<bool> save)
    {
        var requests = RequestCatalog.All.Values.Where(q => Available(q, completed) &&
            (q.Issuer == person || journal.Stage(q.Id) != null && q.Routes.Any(r => r.Helper == person))).ToArray();
        if (requests.Length == 0) { Console.WriteLine("아직 이 사람과 나눌 부탁이 없다."); return; }
        int selected = Choose(requests.Select(q => q.Title).ToArray(), "대화로 돌아간다");
        if (selected < 0) return;
        var q = requests[selected];
        string? stage = journal.Stage(q.Id);
        string key = $"request.{q.Id}";
        if (stage == null)
        {
            Dialogue.Show(key + ".offer", q.Offer);
            Console.WriteLine($"도움을 구할 곳 · {NamesAndActions(q)}");
            if (Choose(["부탁을 맡는다"], "나중에 다시 온다") == 0)
                Change(q, journal, null, "accepted", save, "부탁을 맡았다. " + NamesAndActions(q));
            return;
        }
        if (stage == "accepted")
        {
            if (person == q.Issuer) { Console.WriteLine("도움을 구할 곳 · " + NamesAndActions(q)); return; }
            var methods = q.Routes.Where(r => r.Helper == person).ToArray();
            int index = Choose(methods.Select(r => r.Label).ToArray(), "아직 방법을 정하지 않는다");
            if (index < 0) return;
            var r = methods[index];
            Dialogue.Show($"{key}.{r.Id}.scene", r.Scene);
            if (Choose([r.Action], "다른 방법을 살핀다") == 0)
                Change(q,journal,stage,"ready:"+r.Id,save,r.Prepared + " · " + TownVoices.NameOf(q.Issuer) + "에게 전하자.");
            return;
        }
        var route = q.Routes.Single(r => stage == "ready:"+r.Id || stage == "done:"+r.Id);
        if (stage == "ready:"+route.Id && q.Issuer == person)
        {
            Dialogue.Show($"{key}.{route.Id}.prepared",route.Prepared);
            if (Choose(["이대로 전하고 부탁을 마친다"], "다음에 전한다") == 0)
                Change(q,journal,stage,"done:"+route.Id,save,route.Delivered);
        }
        else if (stage == "ready:"+route.Id) Console.WriteLine(TownVoices.NameOf(q.Issuer) + "에게 전할 준비가 됐다.");
        else if (route.Echoes.TryGetValue(person, out var echo)) Dialogue.Show($"{key}.{route.Id}.echo.{person}",echo);
        else Console.WriteLine("부탁을 무사히 마쳤다.");
    }

    private static void Change(VillageRequest q, RequestJournal journal, string? from, string to, Func<bool> save, string result)
    {
        if (journal.Advance(q,from,to,save)) Dialogue.Show($"request.{q.Id}.{to}.result",result);
        else Console.WriteLine("부탁을 기록하지 못했다. 방금 전 단계가 유지된다.");
    }
}
