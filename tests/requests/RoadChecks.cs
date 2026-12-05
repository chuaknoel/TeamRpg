using System.Reflection;
using System.Text.Json.Nodes;
using TeamRpg;

internal static class RoadChecks
{
    private static readonly Type JournalType = typeof(SaveStore).Assembly.GetType("TeamRpg.RoadJournal", true)!;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

    internal static object Journal(Dictionary<int, RoadVisit>? saved = null) =>
        Activator.CreateInstance(JournalType, Instance, null, [saved], null)!;

    private static Dictionary<int, RoadVisit>? Visits(object journal) =>
        (Dictionary<int, RoadVisit>?)JournalType.GetProperty("Snapshot", Instance)!.GetValue(journal);

    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidDataException("길에서 만난 일 · " + detail);
    }

    internal static string Interact(Action action, string input = "")
    {
        using var keys = new StringReader(input);
        using var screen = new StringWriter();
        var previousInput = Console.In;
        var previousOutput = Console.Out;
        try
        {
            Console.SetIn(keys);
            Console.SetOut(screen);
            action();
        }
        finally
        {
            Console.SetIn(previousInput);
            Console.SetOut(previousOutput);
        }
        return screen.ToString();
    }

    private static string Open(object journal, int chapter, Player player, string input, Func<bool> save) =>
        Interact(() => JournalType.GetMethod("Open", Instance)!.Invoke(journal, [chapter, player, save]), input);

    private static string Recall(object journal, string resident) =>
        Interact(() => JournalType.GetMethod("Recall", Instance)!.Invoke(journal, [resident]));

    internal static void Run(string root)
    {
        var slot = Directory.CreateDirectory(Path.Combine(root, "road")).FullName;
        var original = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "road-v3.json"));
        File.WriteAllBytes(Path.Combine(slot, "save.json"), original);
        var store = new SaveStore(slot);
        Check(store.TryLoad(out var restored, out var reason), reason);
        var game = restored!;
        Check(game.World.RoadMeetings is null && File.ReadAllBytes(store.FilePath).SequenceEqual(original), "v3 읽기 보존");
        var world = game.World with { Requests = new() { ["quiet-wheel"] = "accepted" } };
        Check(store.TrySave(game.Player, game.Items, world, out reason), reason);
        var oldV4 = File.ReadAllBytes(store.FilePath);
        Check(JsonNode.Parse(oldV4)!["version"]!.GetValue<int>() == 4, "주민 부탁이 있는 v4");
        var fresh = Journal();
        static bool ReadOnly() => throw new InvalidOperationException("조회 중 저장 호출");
        Open(fresh, 3, game.Player, "", ReadOnly);
        Check(Visits(fresh) == null, "열리지 않은 장");
        Open(fresh, 4, game.Player, "0", () => false);
        Check(Visits(fresh) == null && File.ReadAllBytes(store.FilePath).SequenceEqual(oldV4), "제시 저장 실패 시 롤백");

        // A completed umbrella scene unlocks its follow-up on the following chapter.
        var prior = new RoadVisit("umbrella-tags", "knots");
        var journal = Journal(new() { [4] = prior });
        bool Save() => store.TrySave(game.Player, game.Items, world with { RoadMeetings = Visits(journal) }, out _);
        Open(journal, 5, game.Player, "0", Save);
        var pending = new RoadVisit("knot-return", null);
        Check(Visits(journal)![5] == pending, "조건을 채운 후속 장면 우선");
        var v5 = File.ReadAllBytes(store.FilePath);
        Check(File.ReadAllBytes(store.BackupPath).SequenceEqual(oldV4), "v4 원본 백업");
        Check(store.TryLoad(out restored, out reason), reason);
        Check(restored!.World.Requests!["quiet-wheel"] == "accepted" && restored.World.RoadMeetings![5] == pending, "v5 보류와 이전 의뢰 복원");
        journal = Journal(restored.World.RoadMeetings);
        Open(journal, 6, game.Player, "99\n0", ReadOnly);
        Open(journal, 6, game.Player, "1", () => false);
        Check(Visits(journal)![5] == pending && !Visits(journal)!.ContainsKey(6), "보류한 장 유지 및 선택 저장 실패 롤백");
        try
        {
            Open(journal, 6, game.Player, "1", () => throw new IOException("저장 실패"));
            throw new InvalidOperationException("저장 예외가 전달되지 않았습니다.");
        }
        catch (TargetInvocationException e) when (e.InnerException is IOException) { }
        Check(Visits(journal)![5] == pending && File.ReadAllBytes(store.FilePath).SequenceEqual(v5), "저장 예외 후 재시도 가능");
        var result = Open(journal, 6, game.Player, "2", Save);
        Check(Visits(journal)![5] == new RoadVisit("knot-return", "height") { HelpedIn = 6 }, "제시한 장에 보관하고 실제 도움 장을 기록");
        var scenes = JsonNode.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Content", "road-meetings.ko.json")))!.AsArray();
        var scene = scenes.Single(s => (string?)s!["id"] == "knot-return")!;
        var option = scene["options"]!.AsArray().Single(o => (string?)o!["id"] == "height")!;
        Check(result.Contains((string)option["result"]!), "확정한 결과문");
        var completed = File.ReadAllBytes(store.FilePath);
        Check(store.TryLoad(out restored, out reason), reason);
        var loaded = Journal(restored!.World.RoadMeetings);
        Check(Open(loaded, 5, game.Player, "", ReadOnly).Contains((string)option["result"]!), "재시작 후 같은 결과");
        Check(Open(loaded, 6, game.Player, "", ReadOnly).Contains((string)option["result"]!), "늦게 해결한 장에서도 방금 마친 상황 재독");
        string echo = (string)option["echo"]!;
        Check(Recall(loaded, (string)scene["resident"]!).Contains(echo) && !Recall(loaded, "moran").Contains(echo), "당사자에게만 나오는 기억");

        Dictionary<int, RoadVisit>[] invalid =
        [
            new() { [5] = pending },
            new() { [4] = new("umbrella-tags", "sketch"), [5] = pending },
            new() { [4] = new("umbrella-tags", null), [5] = pending },
            new() { [4] = prior, [5] = new("knot-return", "missing") },
            new() { [4] = prior, [30] = pending }
        ];
        foreach (var forged in invalid)
            Check(!store.TrySave(game.Player, game.Items, world with { RoadMeetings = forged }, out _), "잘못된 장·선택·순서 저장 거절");
        Check(File.ReadAllBytes(store.FilePath).SequenceEqual(completed), "거절 후 기존 파일 보존");

        foreach (var (eventId, item, optionId) in new[] { ("seed-sill", "패디드 아머", "buckle"), ("awning-shadow", "낡은 짧은 활", "weight") })
        {
            var player = new Player("길 검증", "수렵꾼");
            var equipment = ItemManager.CreateCatalog().Single(i => i.Name == item);
            player.inventory.Add(equipment);
            var gearScene = Journal(new() { [4] = new(eventId, null) });
            var hidden = Open(gearScene, 4, player, "3\n0", ReadOnly);
            Check(!hidden.Contains("[착용") && hidden.Contains("표시된 행동 번호"), "소유만 한 장비는 해금하지 않음");
            Check(player.EquipItem(equipment), "실제 장착");
            var visible = Open(gearScene, 4, player, "3", () => true);
            Check(visible.Contains("[착용") && Visits(gearScene)![4].Choice == optionId, "실제 장착한 장비의 선택");
        }
        Console.WriteLine("PASS 길에서 만난 일 · v3/v4/v5, 보류·재개, 선행 선택, 장비 2종, 결과와 주민 기억, 저장 실패와 손상 보호");
    }
}
