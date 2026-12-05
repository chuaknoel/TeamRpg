using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using TeamRpg;

internal static class M3Regression
{
    private static readonly string[] fixtureNames = { "crown", "family" };
    private static readonly string[] hashes = {
        "C3ED57294D36E9F273B06F72CDEFCB66FC3E560837CAA470877D38CB87CE6D00",
        "9E475A99CC0228D41FDBD281FF28B4016967822A5C02DFF3ED440E4116080352"
    };
    private static int passed, failed;

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var root = Directory.CreateTempSubdirectory("teamrpg-m3-regression-");
        try
        {
            foreach (string source in fixtureNames)
                Run($"실제 M2 v1 → v2 · {source}", () => Migration(root.FullName, source));
            foreach (var bad in new[] { "손상 JSON", "미지원 버전", "v1 필수 필드 누락", "v1에 삽입된 3장", "v2 단계 누락",
                "v2 동의 필드 누락", "v2 잘못된 자료형", "v2 선행 미충족", "미완료 동의", "완료 동의 바꿔치기" })
                Run($"손상·이행 거부 및 백업 보존 · {bad}", () => Damaged(root.FullName, bad));
            Run("선행 조건·본인 답변 전 동의 차단", Gate);
            foreach (var first in new[] { ReportTarget.Crown, ReportTarget.Family })
                foreach (var verdict in new[] { "public", "sealed" })
                    Run($"정착지 9 · {first}/{verdict}", () => MenuRoute(root.FullName, first, verdict));
        }
        finally { root.Delete(recursive: true); }
        Console.WriteLine($"M3 회귀: {passed}/{passed + failed} 통과");
        return failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try { test(); passed++; Console.WriteLine($"[통과] {name}"); }
        catch (Exception ex) { failed++; Console.Error.WriteLine($"[실패] {name} · {ex.GetBaseException().Message}"); }
    }
    private static void Expect(bool result, string label)
    {
        if (!result) throw new InvalidOperationException(label);
    }

    private static byte[] Fixture(string name)
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "fixtures", name + "-v1.json"));
        Expect(Convert.ToHexString(SHA256.HashData(bytes)) == hashes[Array.IndexOf(fixtureNames, name)],
            $"{name} 원본 해시 불일치");
        return bytes;
    }

    private static SaveStore Slot(string root, string name)
    {
        string path = Path.Combine(root, name);
        Directory.CreateDirectory(path);
        return new SaveStore(path);
    }

    private static RestoredGame Load(string directory)
    {
        var slot = new SaveStore(directory);
        bool ok = slot.TryLoad(out var game, out string reason);
        Expect(ok && game != null, reason);
        return game!;
    }

    private static void Save(SaveStore slot, RestoredGame game, WorldCheckpoint world)
    {
        Expect(slot.TrySave(game.Player, game.Items, world, out string reason), reason);
    }

    private static void Migration(string root, string name)
    {
        string path = Path.Combine(root, name);
        var slot = Slot(root, name);
        byte[] original = Fixture(name);
        File.WriteAllBytes(slot.FilePath, original);
        slot = new SaveStore(path);
        var game = Load(path);
        Expect(game.World.ChapterThreeStep == 0 && game.World.GuideConsent == null &&
            original.SequenceEqual(File.ReadAllBytes(slot.FilePath)) && !File.Exists(slot.BackupPath),
            "읽기만으로 v1 변경 또는 진행 생성");
        Save(slot, game, game.World);
        Expect(original.SequenceEqual(File.ReadAllBytes(slot.BackupPath)), "v1 원본 백업 바이트 불일치");
        byte[] v2 = File.ReadAllBytes(slot.FilePath);
        var after = JsonNode.Parse(v2)!.AsObject();
        var world = after["world"]!.AsObject();
        Expect(after["version"]!.GetValue<int>() == 2 && world.ContainsKey("guideConsent") &&
            world["guideConsent"] == null && world["chapterThreeStep"]!.GetValue<int>() == 0, "v2 명시적 기본 상태");
        after["version"] = 1;
        world.Remove("chapterThreeStep");
        world.Remove("guideConsent");
        Expect(JsonNode.DeepEquals(JsonNode.Parse(original), after), "v1 기존 필드가 이행 중 변경됨");
        var resumed = Load(path);
        Save(new SaveStore(path), resumed, resumed.World);
        Expect(v2.SequenceEqual(File.ReadAllBytes(slot.FilePath)) &&
            original.SequenceEqual(File.ReadAllBytes(slot.BackupPath)), "변경 없는 v2 재개·저장이 백업을 회전");
    }

    private static void Damaged(string root, string kind)
    {
        string path = Path.Combine(root, kind);
        var slot = Slot(root, kind);
        byte[] valid = Fixture("crown");
        var document = JsonNode.Parse(valid)!.AsObject();
        var world = document["world"]!.AsObject();
        document["version"] = 2;
        world["chapterThreeStep"] = 0;
        world["guideConsent"] = null;
        switch (kind)
        {
            case "미지원 버전": document["version"] = 69; break;
            case "v1 필수 필드 누락":
                document = JsonNode.Parse(valid)!.AsObject();
                document["player"]!.AsObject().Remove("level"); break;
            case "v1에 삽입된 3장": document["version"] = 1; world["chapterThreeStep"] = 4; world["guideConsent"] = "public"; break;
            case "v2 단계 누락": world.Remove("chapterThreeStep"); break;
            case "v2 동의 필드 누락": world.Remove("guideConsent"); break;
            case "v2 잘못된 자료형": world["chapterThreeStep"] = "0"; break;
            case "v2 선행 미충족": world["chapterTwoStep"] = 3; world["chapterThreeStep"] = 1; break;
            case "미완료 동의": world["chapterThreeStep"] = 3; world["guideConsent"] = "public"; break;
            case "완료 동의 바꿔치기": world["chapterThreeStep"] = 4; world["guideConsent"] = "private"; break;
        }
        byte[] bad = System.Text.Encoding.UTF8.GetBytes(kind == "손상 JSON" ? "{" : document.ToJsonString());
        File.WriteAllBytes(slot.FilePath, bad);
        var reader = new SaveStore(path);
        Expect(!reader.TryLoad(out var partial, out _) && partial == null &&
            bad.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "백업 없는 잘못된 저장을 수락 또는 변경");
        File.WriteAllBytes(slot.BackupPath, valid);
        var recovery = new SaveStore(path);
        var restored = Load(path);
        Expect(restored.Player.Name == "Gale" && restored.World.ChapterThreeStep == 0 &&
            valid.SequenceEqual(File.ReadAllBytes(slot.BackupPath)) && bad.SequenceEqual(File.ReadAllBytes(slot.FilePath)),
            "백업에서 복원하기 전후 파일 출처 불일치");
        Save(recovery, restored, restored.World);
        var held = Directory.GetFiles(path, "save.preserved-*.json");
        Expect(held.Length == 1 && bad.SequenceEqual(File.ReadAllBytes(held[0])) &&
            valid.SequenceEqual(File.ReadAllBytes(slot.BackupPath)) && Load(path).Player.Name == "Gale",
            "백업을 통한 다음 저장에서 원본/복구 기록 훼손");
    }

    private static void Gate()
    {
        var state = new ChapterThreeProgress();
        Expect(!state.EnterRoute(3, "public", "family") && !state.EnterRoute(4, "sealed", "family")
            && !state.ConfirmGuide() && !state.RescueGuide() && !state.ConfirmConsent("private") &&
            state.AskGuide(ReportTarget.Crown, "public") == null && state.Step == 0, "입장 잠금/직접 동의 허용");
        Expect(state.EnterRoute(4, "sealed", "sluice") && state.ConfirmGuide() && state.RescueGuide(), "정상 구조 경로");
        Expect(state.AskGuide(ReportTarget.Crown, "public") == null && state.AskGuide(ReportTarget.Crown, "sealed") == "private",
            "다른 증언 이력으로 답변 요청");
        state.CancelQuestion();
        Expect(!state.ConfirmConsent("private") && state.AskGuide(ReportTarget.Family, "sealed") == null, "취소 뒤 직접 제출 또는 보고처 교체");
        state.Restore(3, null, 4, "sealed", ReportTarget.Crown);
        Expect(!state.ConfirmConsent("private") && state.AskGuide(ReportTarget.Crown, "sealed") == "private" &&
            !state.ConfirmConsent("public") && state.ConfirmConsent("private") &&
            !state.ConfirmConsent("private"), "재개 뒤 재질문·단일 확정");
    }

    // 복원한 실제 게임의 정착지 명령에 표준 입력을 주입한다. 각 호출은 새 게임 객체를 생성한다.
    private static string Menu(string directory, string action, params int[] choices)
    {
        var previousIn = Console.In;
        var previousOut = Console.Out;
        string? previousFolder = Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
        using var reader = new StringReader(string.Join("\n", choices) + "\n");
        using var output = new StringWriter();
        try
        {
            Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", directory);
            Console.SetIn(reader);
            Console.SetOut(output);
            var game = (Game)Activator.CreateInstance(typeof(Game), nonPublic: true)!;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(Game).GetMethod("InitializeGameObjects", flags)!.Invoke(game, new object[] { Load(directory) });
            typeof(Game).GetMethod("ProcessMainMenuChoice", flags)!.Invoke(game, new object[] { action });
            return output.ToString();
        }
        finally
        {
            Console.SetIn(previousIn);
            Console.SetOut(previousOut);
            Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", previousFolder);
        }
    }

    private static void MenuRoute(string root, ReportTarget first, string verdict)
    {
        string id = $"{first}-{verdict}", path = Path.Combine(root, id);
        var slot = Slot(root, id);
        byte[] original = Fixture(first == ReportTarget.Crown ? "crown" : "family");
        File.WriteAllBytes(slot.FilePath, original);
        var game = Load(path);
        var startingWorld = game.World with { ChapterTwoVerdict = verdict };
        if (game.World.ChapterTwoVerdict != verdict)
        {
            string job = first == ReportTarget.Crown ? "검투사" : "암살자";
            var alternate = new Player("교차 이력", job) { Gold = 5270 };
            alternate.EarnExperience(40);
            game = game with { Player = alternate, Items = ItemManager.CreateCatalog() };
        }
        Save(new SaveStore(path), game, startingWorld);
        string scope = first == ReportTarget.Family ? "family" : verdict == "public" ? "public" : "private";
        int readback = scope == "public" ? 1 : scope == "family" ? 2 : 3;
        int gold = game.Player.Gold, xp = game.Player.Experience;
        var story = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "chapter3.ko.json")))!;
        string Line(string group, string key, string field) => story[group]![key]![field]!.GetValue<string>();
        string Scene(string name) => story["scenes"]![name]!.GetValue<string>();
        void Stable(int step, string? confirmed)
        {
            var reload = Load(path);
            Expect(reload.World.ChapterThreeStep == step && reload.World.GuideConsent == confirmed &&
                reload.World.Recipient == first && reload.World.ChapterTwoVerdict == verdict &&
                reload.Player.Job == game.Player.Job && reload.Player.Gold == gold &&
                reload.Player.Experience == xp && reload.Campaign.PermitCount == 1,
                $"{id} 단계/동의/보상 재개 불일치");
        }
        string[] puzzles = { verdict == "public" ? "sidepath" : "sluice", "signal", "rescue" };
        int[] correct = { verdict == "public" ? 2 : 3, 2, 1 };
        for (int step = 0; step < 3; step++)
        {
            byte[] before = File.ReadAllBytes(slot.FilePath), backup = File.ReadAllBytes(slot.BackupPath);
            string wrong = Menu(path, "9", correct[step] == 1 ? 2 : 1, 0);
            Expect(wrong.Contains(Line("puzzles", puzzles[step], "retry")) && before.SequenceEqual(File.ReadAllBytes(slot.FilePath)) &&
                backup.SequenceEqual(File.ReadAllBytes(slot.BackupPath)), $"{id} 오답·취소로 파일 변경");
            if (step == 0)
                Expect(wrong.Contains(Scene(verdict == "public" ? "entryPublic" : "entrySealed")), "진입 대사 불일치");
            string success = Menu(path, "9", correct[step], 0);
            Expect(success.Contains(Line("puzzles", puzzles[step], "success")) && before.SequenceEqual(File.ReadAllBytes(slot.BackupPath)),
                $"{id} 실제 체크포인트 누락");
            Stable(step + 1, null);
        }
        byte[] rescue = File.ReadAllBytes(slot.FilePath);
        string noConsent = Menu(path, "9", 1, readback == 1 ? 2 : 1, 0);
        Expect(noConsent.Contains(Line("consent", scope, "answer")) && !noConsent.Contains(Line("consent", scope, "confirmed")) &&
            rescue.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "잘못된 되읽기와 면담 취소 후 기록");
        string confirmedText = Menu(path, "9", 1, readback, 0);
        Expect(confirmedText.Contains(Line("consent", scope, "readback")) && confirmedText.Contains(Line("consent", scope, "confirmed")) &&
            rescue.SequenceEqual(File.ReadAllBytes(slot.BackupPath)), "본인 동의 확정 체크포인트");
        Stable(4, scope);
        byte[] completed = File.ReadAllBytes(slot.FilePath);
        string revisit = Menu(path, "9", 0);
        Expect(revisit.Contains("길잡이의 응답 확인") &&
            revisit.Contains(Line("consent", scope, "confirmed")) && !revisit.Contains(Line("consent", scope, "question")) &&
            completed.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "완료 후 재방문 변경");
        if (scope == "public")
            Expect(revisit.Contains("여울"), "허용된 점호 선택명이 완료 기록에서 누락됨");
        else
            Expect(!confirmedText.Contains("여울") && !noConsent.Contains("여울") && !revisit.Contains("여울"),
                "본인이 허용하지 않은 선택명 표시");
        Stable(4, scope);
    }
}
