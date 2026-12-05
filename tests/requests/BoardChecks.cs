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
        var series = quests.Where(q => q.When.Count != 0).SelectMany(q => q.When.Keys.Select(key => (key, q)))
            .ToLookup(e => e.key, e => e.q);
        Check(series["c16.loan"].Select(q => q.When["c16.loan"]).Order().SequenceEqual(new[] {"token","turn","witness"}), "공구 반납 세 가지 의뢰");
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, "Content", "season", "ch21.ko.json")))
            Check(series["c20.light"].Select(q => q.When["c20.light"]).Order().SequenceEqual(new[] {"pass","pier","raft"}), "등불 인계 세 가지 의뢰");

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
            string filtered = Board(chapter, facts, journal(null), ReadOnly, "F " + q.Title, "0");
            Check(filtered.Split("[현장 주민 부탁]").Last().Contains(index + ". [새 부탁] " + q.Title), "검색 뒤 원래 번호");
            string reset = Board(chapter, facts, journal(null), ReadOnly, "F 검색결과없음", "L", "0");
            Check(reset.Contains("일치하는 부탁이 없습니다.") && reset.Split("[현장 주민 부탁]").Last().Contains(q.Title), "검색 초기화");
            foreach (var other in q.When.Keys.SelectMany(k => series[k]).Where(other => other != q).Distinct())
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

        // Optional paths are chapter-complete saves produced by the release playthrough.
        foreach (string source in sampleSlots)
        {
            string dir = Directory.CreateDirectory(Path.Combine(testRoot, "sample-" + Guid.NewGuid().ToString("N"))).FullName;
            var store = new SaveStore(dir);
            var original = File.ReadAllBytes(source);
            File.WriteAllBytes(store.FilePath, original);
            Check(store.TryLoad(out var game, out _), "원본 슬롯");
            var world = game!.World;
            var facts = world.Season!.Facts;
            int chapter = world.Season.Chapter;
            var q = quests.Where(q => q.When.Count != 0 && q.AfterChapter <= chapter &&
                q.When.All(p => facts.GetValueOrDefault(p.Key) == p.Value) && !(world.Requests?.ContainsKey(q.Id) ?? false))
                .OrderByDescending(q => q.AfterChapter).First();
            if (q.When.ContainsKey("c20.light") && world.Requests != null)
            {
                var legacy = new SaveStore(Path.Combine(dir, "no-requests"));
                var noRequests = world with { Requests = null };
                Check(legacy.TrySave(game.Player, game.Items, noRequests, out _), "부탁 없는 M20 v3 슬롯 생성");
                byte[] v3 = File.ReadAllBytes(legacy.FilePath);
                using var format = JsonDocument.Parse(v3);
                Check(format.RootElement.GetProperty("version").GetInt32() == 3 && legacy.TryLoad(out _, out _), "v3 원형");
                object first = journal(null);
                string menu = Board(chapter, facts, first, ReadOnly, "0");
                Board(chapter, facts, first, () => legacy.TrySave(game.Player, game.Items,
                    noRequests with { Requests = states(first) }, out _), Number(menu, q), "1", "0");
                Check(legacy.TryLoad(out var upgraded, out _) && upgraded!.World.Requests![q.Id] == "accepted" &&
                    File.ReadAllBytes(legacy.BackupPath).SequenceEqual(v3), "첫 등불 의뢰에서 v3→v4 원본 백업");
            }
            var j = journal(world.Requests);
            bool Save() => store.TrySave(game.Player, game.Items, world with {Requests = states(j)}, out _);
            string listing = Board(chapter, facts, j, ReadOnly, "0");
            Check(File.ReadAllBytes(store.FilePath).SequenceEqual(original), "구 슬롯 조회 시 바이트 보존");
            Board(chapter, facts, j, Save, Number(listing, q), "1", "0");
            Check(store.TryLoad(out var accepted, out _) && accepted!.World.Requests![q.Id] == "accepted" &&
                File.ReadAllBytes(store.BackupPath).SequenceEqual(original), "v4 재개 및 이전 백업");
            j = journal(accepted!.World.Requests);
            if (q.When.ContainsKey("c20.light") && chapter == q.AfterChapter)
            {
                world = AdvanceWithRequest(store, accepted, q.Id);
                j = journal(world.Requests);
            }
            facts = world.Season!.Facts;
            int finalChapter = world.Season.Chapter;
            listing = Board(finalChapter, facts, j, ReadOnly, "0");
            Board(finalChapter, facts, j, Save, Number(listing, q), "1", "1", "1", "0");
            Check(store.TryLoad(out var finished, out _) && finished!.World.Requests![q.Id] == "done:" + q.Routes[0].Id &&
                finished.World.Season!.Facts.SequenceEqual(facts), "의뢰 완료 뒤 본편 선택 유지");
            var bytes = File.ReadAllBytes(store.FilePath);
            var other = series[q.When.Keys.First()].First(other => other != q);
            Check(!store.TrySave(game.Player, game.Items, world with { Requests = new() {[other.Id] = "done:" + other.Routes[0].Id} }, out _) &&
                File.ReadAllBytes(store.FilePath).SequenceEqual(bytes), "불가능한 의뢰 조합으로 세이브 덮어쓰기 방지");
            Console.WriteLine($"PASS M{chapter} 실플레이 슬롯 → v4 {q.Id} · 조회·이전 백업·M{finalChapter} 종결 뒤 재개·완료");
        }
    }

    private static WorldCheckpoint AdvanceWithRequest(SaveStore store, RestoredGame game, string id)
    {
        var world = game.World;
        var third = new ChapterThreeProgress();
        third.Restore(world.ChapterThreeStep, world.GuideConsent, world.ChapterTwoStep, world.ChapterTwoVerdict, world.Recipient);
        var open = typeof(SeasonJourney).Assembly.GetType("TeamRpg.SeasonConsole", true)!.GetMethod("Open")!;
        int latest = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Content", "season"), "ch*.ko.json")
            .Max(path => int.Parse(Path.GetFileName(path).Split('.')[0].AsSpan(2)));
        for (int chapter = world.Season!.Chapter + 1; chapter <= latest; chapter++)
        {
            var journey = new SeasonJourney(world.Season);
            string Play(IEnumerable<string> keys, Func<bool> save)
            {
                using var input = new StringReader(string.Join("\n", keys.Append("0")));
                using var output = new StringWriter();
                var oldIn = Console.In;
                var oldOut = Console.Out;
                try
                {
                    Console.SetIn(input);
                    Console.SetOut(output);
                    open.Invoke(null, [journey, third, world.Recipient, world.ChapterTwoVerdict, save,
                        (Func<string,bool>)(_ => true), (Action<string,string>)((_,_) => {})]);
                }
                finally { Console.SetOut(oldOut); Console.SetIn(oldIn); }
                return output.ToString();
            }
            var menu = Play([], () => throw new InvalidOperationException("조회 시 저장"));
            string next = menu.Split('\n').Single(s => s.Contains(". 다음 장 ·")).Split('.')[0].Trim();
            using var fixture = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "paths", $"ch{chapter}.json")));
            var route = fixture.RootElement.EnumerateArray().First(test => test.GetProperty("guide").GetString() == world.GuideConsent);
            var commands = route.GetProperty("commands").EnumerateArray().Select(n => n.GetInt32().ToString());
            Play(commands.Prepend(next), () => store.TrySave(game.Player, game.Items, world with { Season = journey.State }, out _));
            Check(store.TryLoad(out var resumed, out _) && resumed!.World.Season!.Chapter == chapter &&
                resumed.World.Season.Facts.GetValueOrDefault($"c{chapter}.done") == "yes" && resumed.World.Requests![id] == "accepted",
                $"의뢰 유지하며 제{chapter}장 완료·재실행");
            world = resumed!.World;
        }
        return world;
    }
}
