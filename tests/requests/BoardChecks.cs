using System.Reflection;
using System.Text.Json;
using TeamRpg;

internal static class BoardChecks
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    internal static void Run(string[] sampleSlots, string testRoot, Func<Dictionary<string,string>?,object> journal,
        Func<object, Dictionary<string,string>?> states)
    {
        var assembly = typeof(SaveStore).Assembly;
        const BindingFlags lookup = BindingFlags.Static | BindingFlags.NonPublic;
        var open = assembly.GetType("TeamRpg.ResidentRequests", true)!.GetMethod("OpenBoard", lookup)!;
        var direct = assembly.GetType("TeamRpg.TownVoices", true)!.GetMethod("BrowseFrom", lookup)!;
        var validate = assembly.GetType("TeamRpg.RequestJournal", true)!.GetMethod("Validate", lookup)!;
        string modules = Path.Combine(AppContext.BaseDirectory, "Content", "requests");
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var quests = Directory.GetFiles(modules, "*.ko.json").Order()
            .SelectMany(file => JsonSerializer.Deserialize<Quest[]>(File.ReadAllBytes(file), options)!).ToArray();
        var alternatives = quests.Where(q => q.When.ContainsKey("c16.loan")).ToArray();
        Check(alternatives.Length == 3 && alternatives.Select(q => q.When["c16.loan"]).ToHashSet()
            .SetEquals(["token","witness","turn"]), "공구 반납 세 가지 의뢰");

        static string Capture(Action run, string[] keys, bool checkReturn = true)
        {
            using var input = new StringReader(string.Join("\n", keys.Append("field-next")));
            using var output = new StringWriter();
            var priorIn = Console.In;
            var priorOut = Console.Out;
            try
            {
                Console.SetIn(input);
                Console.SetOut(output);
                run();
                if (checkReturn) Check(input.ReadLine() == "field-next", "0은 어느 단계에서도 다음 현장 입력을 소비하지 않아야 한다.");
            }
            finally { Console.SetOut(priorOut); Console.SetIn(priorIn); }
            return output.ToString();
        }
        string Board(int completed, IReadOnlyDictionary<string,string> facts, object j, Func<bool> save, params string[] keys) =>
            Capture(() => open.Invoke(null, [completed, facts, j, save]), keys);
        string Person(int completed, IReadOnlyDictionary<string,string> facts, object j, string name, params string[] keys) =>
            Capture(() => direct.Invoke(null, [completed, facts, j, (Func<bool>)ReadOnly, name]), keys);
        static string Number(string board, Quest q) => board.Split('\n').Single(line => line.Contains(q.Title)).Split('.')[0].Trim();
        static bool ReadOnly() => throw new InvalidOperationException("조회 중 저장 시도");

        var noFacts = new Dictionary<string,string>();
        foreach (string name in new[] {"모란", " MORAN "})
        {
            string greeting = Person(0, noFacts, journal(null), name, "0");
            Check(greeting.Contains("[모란 ·") && !greeting.Contains("[정착지 사람들]"), "목록 없이 바로 대화 " + name);
        }
        foreach (string name in new[] {"금설", "없는 이름"})
            Check(Person(0, noFacts, journal(null), name).Contains("지금 만날 수 있는 이름"), "잠긴/없는 주민에서 현장 복귀");
        Check(Person(0, noFacts, journal(null), "모란", "L", "0").Contains("[정착지 사람들]"), "직행 후 다른 주민 찾기");
        foreach (var q in quests)
        {
            var facts = q.When;
            int chapter = q.AfterChapter;
            string earlier = Board(chapter - 1, facts, journal(null), ReadOnly, "0");
            string board = Board(chapter, facts, journal(null), ReadOnly, "0");
            Check(!earlier.Contains(q.Title) && board.Contains(q.Title), "등장 시점 " + q.Id);
            string index = Number(board, q);
            foreach (var other in alternatives.Where(other => q.When.ContainsKey("c16.loan") && other != q))
            {
                Check(!board.Contains(other.Title), "선택 밖의 의뢰가 보임 " + other.Id);
                string otherOffers = Capture(() => direct.Invoke(null, [chapter, facts, journal(null), (Func<bool>)ReadOnly, other.Issuer]),
                    ["R", "0", "0"], checkReturn: false);
                Check(!otherOffers.Contains(other.Title), "주민 화면도 같은 조건");
                bool refused = false;
                try { validate.Invoke(null, [new Dictionary<string,string> {[other.Id] = "accepted"}, chapter, facts]); }
                catch (TargetInvocationException error) when (error.InnerException is InvalidDataException) { refused = true; }
                Check(refused, "다른 반납 방식 의뢰 저장 불가");
            }
            Check(Board(chapter, facts, journal(null), ReadOnly, index, "0").Contains(q.Title), "제안만 읽고 현장 복귀");
            foreach (var (route, n) in q.Routes.Select((r, i) => (r, i + 1)))
            {
                var j = journal(null);
                int writes = 0;
                bool Save() { writes++; return true; }
                Board(chapter, facts, j, Save, index, "1", "0");
                Check(states(j)![q.Id] == "accepted" && writes == 1, "수락 후 복귀");
                j = journal(states(j));
                Board(chapter, facts, j, ReadOnly, "1", n.ToString(), "0");
                Check(states(j)![q.Id] == "accepted", "협력자 만난 뒤 복귀");
                Board(chapter, facts, j, () => false, "1", n.ToString(), "1");
                Check(states(j)![q.Id] == "accepted", "협력 단계 실패 롤백");
                Board(chapter, facts, j, Save, "1", n.ToString(), "1", "0");
                j = journal(states(j));
                Check(states(j)![q.Id] == "ready:" + route.Id && writes == 2, "반납 준비 후 재개");
                Board(chapter, facts, j, () => false, "1", "1");
                Check(states(j)![q.Id] == "ready:" + route.Id, "전달 실패 롤백");
                string done = Board(chapter, facts, j, Save, "1", "1", "0");
                Check(done.Contains(route.Delivered) && states(j)![q.Id] == "done:" + route.Id && writes == 3, "방법별 전달");
                Check(!Board(chapter, facts, j, ReadOnly, "0").Contains(q.Title), "완료 중복 방지");
                foreach (string actor in new[] {q.Issuer, route.Helper})
                    Check(Person(chapter, facts, j, actor, "0").Contains(route.Echoes[actor]), "현장 직행 후일담 " + actor);
            }
        }
        Console.WriteLine($"PASS 현장 바로가기 {quests.Length}편/{quests.Sum(q => q.Routes.Length)}결말 · 반납 조건·부분 재개·한 번에 복귀·쓰기 실패");

        // Optional paths are copies of actual M16 saves produced by the release playthrough.
        foreach (string source in sampleSlots)
        {
            string dir = Directory.CreateDirectory(Path.Combine(testRoot, "m16-" + Guid.NewGuid().ToString("N"))).FullName;
            var store = new SaveStore(dir);
            var original = File.ReadAllBytes(source);
            File.WriteAllBytes(store.FilePath, original);
            Check(store.TryLoad(out var game, out _), "M16 원본 슬롯");
            var world = game!.World;
            var facts = world.Season!.Facts;
            var q = alternatives.Single(q => q.When["c16.loan"] == facts["c16.loan"]);
            var j = journal(world.Requests);
            bool Save() => store.TrySave(game.Player, game.Items, world with {Requests = states(j)}, out _);
            string listing = Board(16, facts, j, ReadOnly, "0");
            Check(File.ReadAllBytes(store.FilePath).SequenceEqual(original), "구 슬롯 조회 시 바이트 보존");
            Board(16, facts, j, Save, Number(listing, q), "1", "0");
            Check(store.TryLoad(out var accepted, out _) && accepted!.World.Requests![q.Id] == "accepted" &&
                File.ReadAllBytes(store.BackupPath).SequenceEqual(original), "v4 재개 및 이전 백업");
            j = journal(accepted!.World.Requests);
            listing = Board(16, facts, j, ReadOnly, "0");
            Board(16, facts, j, Save, Number(listing, q), "1", "1", "1", "0");
            Check(store.TryLoad(out var finished, out _) && finished!.World.Requests![q.Id] == "done:" + q.Routes[0].Id &&
                finished.World.Season!.Facts.SequenceEqual(facts), "의뢰 완료 뒤 본편 선택 유지");
            var bytes = File.ReadAllBytes(store.FilePath);
            var other = alternatives.First(other => other != q);
            Check(!store.TrySave(game.Player, game.Items, world with { Requests = new() {[other.Id] = "done:" + other.Routes[0].Id} }, out _) &&
                File.ReadAllBytes(store.FilePath).SequenceEqual(bytes), "불가능한 의뢰 조합으로 세이브 덮어쓰기 방지");
            Console.WriteLine($"PASS M16 실플레이 슬롯 → v4 {q.Id} · 조회/이전 백업·수락 재개·완료");
        }
    }
}
