using System.Text.Json;

namespace TeamRpg;

internal sealed record RequestRoute(string Id, string Helper, string Label, string Scene, string Action,
    string Prepared, string Delivered, Dictionary<string,string> Echoes);
internal sealed record VillageRequest(string Id, string Title, string Issuer, string Offer, RequestRoute[] Routes)
{
    public RoadVisit? AfterRoad { get; init; }
    public int AfterChapter { get; init; }
    public Dictionary<string,string> When { get; init; } = new();
}

internal static class RequestCatalog
{
    private static readonly Lazy<Dictionary<string,VillageRequest>> data = new(Load);
    internal static IReadOnlyDictionary<string,VillageRequest> All => data.Value;

    private static bool Empty(params string?[] fields) => fields.Any(string.IsNullOrWhiteSpace);

    private static Dictionary<string,VillageRequest> Load()
    {
        var result = new Dictionary<string,VillageRequest>(StringComparer.Ordinal);
        string directory = Dialogue.Asset("requests");
        var files = new List<string> { Dialogue.Asset("requests.ko.json") };
        if (Directory.Exists(directory)) files.AddRange(Directory.EnumerateFiles(directory, "*.ko.json").Order(StringComparer.Ordinal));
        var books = SeasonCatalog.Load();
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        foreach (string path in files)
        {
            using var file = File.OpenRead(path);
            Add(Path.GetFileName(path), JsonSerializer.Deserialize<VillageRequest[]>(file, options));
        }
        Add("road-requests.ko.json", RoadRequests.Load(options));
        return result;

        void Add(string source, VillageRequest[]? definitions)
        {
            if (definitions is not { Length: > 0 }) throw new InvalidDataException($"{source} · 주민 부탁이 없습니다.");
            foreach (var q in definitions)
            {
                if (q == null || Empty(q.Id,q.Title,q.Issuer,q.Offer) || !result.TryAdd(q.Id, q) ||
                    !TownVoices.Knows(q.Issuer) || q.Routes is not { Length: >= 2 } ||
                    q.AfterChapter < 0 || q.AfterChapter > books.Keys.Max() || q.When == null ||
                    q.When.Any(p => !books.Values.Any(book => book.Number <= q.AfterChapter &&
                        book.Facts.TryGetValue(p.Key, out var values) && values.Contains(p.Value))))
                    throw new InvalidDataException($"{source} · 부탁·등장 시점·완료한 장의 선택을 확인하세요 · {q?.Id}");
                var routes = new HashSet<string>(StringComparer.Ordinal);
                foreach (var r in q.Routes)
                {
                    if (r == null || Empty(r.Id,r.Helper,r.Label,r.Scene,r.Action,r.Prepared,r.Delivered) ||
                        !routes.Add(r.Id) || !TownVoices.Knows(r.Helper) || r.Helper == q.Issuer ||
                        r.Echoes == null || !r.Echoes.ContainsKey(q.Issuer) || !r.Echoes.ContainsKey(r.Helper) ||
                        r.Echoes.Any(pair => !TownVoices.Knows(pair.Key) || Empty(pair.Value)))
                        throw new InvalidDataException($"{source} · {q.Id}/{r?.Id}의 주민·방법·후일담을 확인하세요.");
                }
            }
        }
    }
}

internal sealed class RequestJournal
{
    private Dictionary<string,string> entries;
    internal RequestJournal(Dictionary<string,string>? stored = null) =>
        entries = stored == null ? new(StringComparer.Ordinal) : new(stored, StringComparer.Ordinal);

    internal Dictionary<string,string>? Snapshot => entries.Count == 0 ? null : new(entries, StringComparer.Ordinal);
    internal RoadJournal? Road { get; init; }
    internal Func<int>? CurrentChapter { get; init; }

    internal bool Offers(VillageRequest q, int completed, IReadOnlyDictionary<string,string>? facts) =>
        ResidentRequests.Available(q, completed, facts) &&
        RoadRequests.Unlocked(q, Road?.Entries, CurrentChapter?.Invoke() ?? 0, completed);

    internal string? Stage(string id) => entries.GetValueOrDefault(id);

    internal static void Validate(Dictionary<string,string>? saved, int completed, IReadOnlyDictionary<string,string>? facts)
        => ValidateWorld(saved, completed, facts, null, 0);

    internal static void ValidateWorld(Dictionary<string,string>? saved, int completed, IReadOnlyDictionary<string,string>? facts,
        IReadOnlyDictionary<int,RoadVisit>? visits, int current)
    {
        if (saved == null) return;
        if (saved.Count == 0) throw new InvalidDataException("주민 부탁 기록이 비어 있습니다.");
        foreach (var (id, stage) in saved)
            if (!RequestCatalog.All.TryGetValue(id, out var q) || !ResidentRequests.Available(q, completed, facts) ||
                !RoadRequests.Unlocked(q, visits, current, completed) || stage != "accepted" &&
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
    internal static bool Available(VillageRequest q, int completed, IReadOnlyDictionary<string,string>? facts) =>
        completed >= q.AfterChapter && q.When.All(p => facts?.GetValueOrDefault(p.Key) == p.Value) &&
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

    internal static bool Echoes(string person, RequestJournal journal, bool replayRoad = false)
    {
        bool hasRoadMemory = false;
        using var passage = Dialogue.BeginPassage();
        foreach (var q in RequestCatalog.All.Values)
        {
            string? stage = journal.Stage(q.Id);
            var route = q.Routes.FirstOrDefault(r => stage == "done:" + r.Id);
            if (route == null || !route.Echoes.TryGetValue(person, out var line)) continue;
            string key = $"request.{q.Id}.{route.Id}.echo.{person}";
            if (q.AfterRoad != null)
            {
                hasRoadMemory = true;
                if (replayRoad || !Dialogue.WasShown(key, line)) Dialogue.Show(key, line);
            }
            else if (!replayRoad) Dialogue.Show(key, line);
        }
        return hasRoadMemory;
    }

    private static int Choose(IReadOnlyList<string> labels, string back, Action? returnToSearch = null)
    {
        for (int i = 0; i < labels.Count; i++) Console.WriteLine($"{i+1}. {labels[i]}");
        if (returnToSearch != null) Console.WriteLine("L. 검색 결과로 (Esc)");
        Console.WriteLine($"0. {back}" + (returnToSearch == null ? " (Esc)" : ""));
        while (true)
        {
            Console.Write("선택: ");
            string? input = Screen.ReadChoice(escapeAsBack: true, escapeValue: returnToSearch == null ? "0" : "L")?.Trim();
            if (input == null || input == "0") return -1;
            if (returnToSearch != null && input.Equals("L", StringComparison.OrdinalIgnoreCase))
            {
                returnToSearch();
                return -1;
            }
            if (int.TryParse(input,out var n) && n >= 1 && n <= labels.Count) return n-1;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    internal static void Open(string person, int completed, IReadOnlyDictionary<string,string> facts, RequestJournal journal, Func<bool> save)
    {
        var requests = RequestCatalog.All.Values.Where(q => journal.Offers(q, completed, facts) &&
            (q.Issuer == person || journal.Stage(q.Id) != null && q.Routes.Any(r => r.Helper == person))).ToArray();
        if (requests.Length == 0) { Console.WriteLine("아직 이 사람과 나눌 부탁이 없다."); return; }
        int selected = Choose(requests.Select(q => q.Title).ToArray(), "대화로 돌아간다");
        if (selected >= 0) Act(requests[selected], person, journal, save);
    }

    internal static void OpenBoard(int completed, IReadOnlyDictionary<string,string> facts, RequestJournal journal, Func<bool> save)
    {
        string filter = "";
        while (true)
        {
            Console.WriteLine("\n[현장 주민 부탁]");
            var entries = RequestCatalog.All.Values.Where(q => journal.Offers(q, completed, facts))
                .Select(q => (Quest: q, Stage: journal.Stage(q.Id)))
                .Where(e => e.Stage?.StartsWith("done:", StringComparison.Ordinal) != true)
                .OrderBy(e => e.Stage == null).ThenByDescending(e => e.Quest.AfterRoad != null).ThenByDescending(e => e.Quest.AfterChapter).ToArray();
            var labels = entries.Select(e => (e.Stage switch
            {
                null => "[새 부탁] ", "accepted" => "[도움 구하기] ", _ => "[전달할 일] "
            }) + e.Quest.Title + " · " + TownVoices.NameOf(e.Quest.Issuer)).ToArray();
            var visible = Enumerable.Range(0, entries.Length).Where(i => labels[i].Contains(filter, StringComparison.OrdinalIgnoreCase)
                || entries[i].Quest.Routes.Any(r => TownVoices.NameOf(r.Helper).Contains(filter, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (entries.Length == 0) Console.WriteLine("지금 맡거나 이어 갈 부탁이 없다.");
            else if (visible.Length == 0) Console.WriteLine("일치하는 부탁이 없습니다.");
            foreach (int i in visible) Console.WriteLine($"{i + 1}. {labels[i]}");
            Console.WriteLine("F 검색어. 제목·주민으로 찾기   L. 전체 목록");
            Console.WriteLine("0. 원래 현장으로");
            Console.Write("선택: ");
            string? input = Screen.ReadChoice()?.Trim();
            if (input == null || input == "0") return;
            if (string.Equals(input, "L", StringComparison.OrdinalIgnoreCase)) { filter = ""; continue; }
            if (input.StartsWith("F ", StringComparison.OrdinalIgnoreCase)) { filter = input[2..].Trim(); continue; }
            if (!int.TryParse(input, out int number) || !visible.Contains(number - 1))
            { Console.WriteLine("화면에 표시된 번호를 입력하세요."); continue; }
            int selected = number - 1;
            var q = entries[selected].Quest;
            bool reopenSearch = false;
            Action? returnToSearch = filter.Length > 0 ? () => reopenSearch = true : null;
            while (journal.Stage(q.Id)?.StartsWith("done:", StringComparison.Ordinal) != true)
            {
                if (Act(q, null, journal, save, returnToSearch)) continue;
                if (reopenSearch) break;
                return;
            }
        }
    }

    // On the board the player contacts the chosen helper directly. At a resident's
    // own prompt the scene and the saved transition are the same, limited to that person.
    private static bool Act(VillageRequest q, string? person, RequestJournal journal, Func<bool> save,
        Action? returnToSearch = null)
    {
        bool board = person == null;
        int Ask(IReadOnlyList<string> labels, string back) =>
            Choose(labels, board ? "원래 현장으로" : back, returnToSearch);
        string? stage = journal.Stage(q.Id);
        string key = $"request.{q.Id}";
        if (stage == null)
        {
            Dialogue.Show(key + ".offer", q.Offer);
            Console.WriteLine($"도움을 구할 곳 · {NamesAndActions(q)}");
            return Ask(["부탁을 맡는다"], "나중에 다시 온다") == 0 &&
                Change(q, journal, null, "accepted", save, board ? "부탁을 맡았다." : "부탁을 맡았다. " + NamesAndActions(q));
        }
        if (stage == "accepted")
        {
            if (person == q.Issuer) { Console.WriteLine("도움을 구할 곳 · " + NamesAndActions(q)); return false; }
            var methods = q.Routes.Where(r => board || r.Helper == person).ToArray();
            int index = Ask(methods.Select(r => board ? TownVoices.NameOf(r.Helper) + " · " + r.Label : r.Label).ToArray(),
                "아직 방법을 정하지 않는다");
            if (index < 0) return false;
            var r = methods[index];
            Dialogue.Show($"{key}.{r.Id}.scene", r.Scene);
            return Ask([r.Action], "다른 방법을 살핀다") == 0 &&
                Change(q,journal,stage,"ready:"+r.Id,save,
                    (board ? "" : r.Prepared + " · ") + TownVoices.NameOf(q.Issuer) + "에게 전하자.");
        }
        var route = q.Routes.Single(r => stage == "ready:"+r.Id || stage == "done:"+r.Id);
        if (stage == "ready:"+route.Id && (board || q.Issuer == person))
        {
            Dialogue.Show($"{key}.{route.Id}.prepared",route.Prepared);
            return Ask([board ? TownVoices.NameOf(q.Issuer) + "에게 전하고 부탁을 마친다" : "이대로 전하고 부탁을 마친다"],
                "다음에 전한다") == 0 &&
                Change(q,journal,stage,"done:"+route.Id,save,route.Delivered);
        }
        else if (stage == "ready:"+route.Id) Console.WriteLine(TownVoices.NameOf(q.Issuer) + "에게 전할 준비가 됐다.");
        else if (person != null && route.Echoes.TryGetValue(person, out var echo)) Dialogue.Show($"{key}.{route.Id}.echo.{person}",echo);
        else Console.WriteLine("부탁을 무사히 마쳤다.");
        return false;
    }

    private static bool Change(VillageRequest q, RequestJournal journal, string? from, string to, Func<bool> save, string result)
    {
        if (!journal.Advance(q,from,to,save))
        {
            Console.WriteLine("부탁을 기록하지 못했다. 방금 전 단계가 유지된다.");
            return false;
        }
        Dialogue.Show($"request.{q.Id}.{to}.result",result);
        return true;
    }
}
