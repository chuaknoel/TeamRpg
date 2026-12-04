using System.Reflection;
using System.Text.Json;
using TeamRpg;

internal static partial class M2Regression
{
    private static int passed;
    private static int failed;

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var folder = Directory.CreateTempSubdirectory("teamrpg-m2-regression-");
        try
        {
            foreach (var job in new[] { "검투사", "수렵꾼", "암살자", "육군 이등별" })
                Run($"성장 경계 · {job}", () => Growth(job));
            Run("2장 잠금 및 잘못된 단계 복원 거부", ChapterGuards);
            foreach (var recipient in new[] { ReportTarget.Crown, ReportTarget.Family })
                foreach (var verdict in new[] { "public", "sealed" })
                    Run($"제2장 정상 콘솔 · {recipient}/{verdict}", () => ChapterRoute(recipient, verdict));
            SaveChecks(folder.FullName);
        }
        finally { folder.Delete(recursive: true); }
        Console.WriteLine($"M2 회귀: {passed}/{passed + failed} 통과");
        return failed == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            passed++;
            Console.WriteLine($"[통과] {name}");
        }
        catch (Exception ex)
        {
            failed++;
            Console.Error.WriteLine($"[실패] {name} · {ex.GetBaseException().Message}");
        }
    }

    private static void Expect(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException(reason);
    }

    private static void Growth(string job)
    {
        var player = new Player("성장", job);
        int hp = player.MaxHealth, attack = player.BaseAttack;
        player.Health = 1;
        player.EarnExperience(29);
        if (job == "육군 이등별")
        {
            player.EarnExperience(int.MaxValue);
            Expect(player.Experience == 0 && player.Level == 1 && player.MaxHealth == 15000 &&
                player.BaseAttack == 2000 && player.Health == 1, "특수 직업 성장 예외");
            return;
        }
        Expect(player.Experience == 29 && player.Level == 1 && player.Health == 1, "29 XP 경계");
        player.EarnExperience(1);
        Expect(player.Level == 2 && player.BaseAttack == attack + 2 &&
            player.MaxHealth == hp + 10 && player.Health == 11, "30 XP 레벨업 변화량");
        player.EarnExperience(int.MaxValue);
        player.EarnExperience(10);
        Expect(player.Experience == 120 && player.Level == 5 && player.BaseAttack == attack + 8 &&
            player.MaxHealth == hp + 40 && player.Health == 41, "레벨·경험치 상한 또는 중복 성장");
    }

    private static CampaignProgress Campaign(ReportTarget? target = null)
    {
        var result = new CampaignProgress();
        if (target.HasValue)
        {
            Expect(result.Accept() && result.ReadLedger() && result.InspectSite(true) &&
                result.Report(target.Value), "1장 선행 픽스처 구성");
        }
        return result;
    }

    private static string Visit(ChapterTwoProgress chapter, CampaignProgress campaign, Action checkpoint,
        params int[] choices)
    {
        // 실제 콘솔 메뉴의 줄 입력과 출력. 별도 테스트 프로세스에서 실행한다.
        var originalOut = Console.Out;
        var originalIn = Console.In;
        using var input = new StringReader(string.Join("\n", choices) + "\n");
        using var output = new StringWriter();
        try
        {
            Console.SetIn(input);
            Console.SetOut(output);
            var console = typeof(ChapterTwoProgress).Assembly.GetType("TeamRpg.ChapterTwoConsole", true)!;
            console.GetMethod("Open", BindingFlags.Static | BindingFlags.Public)!
                .Invoke(null, new object[] { chapter, campaign, checkpoint });
            return output.ToString();
        }
        finally { Console.SetOut(originalOut); Console.SetIn(originalIn); }
    }

    private static void ChapterGuards()
    {
        var chapter = new ChapterTwoProgress();
        int updates = 0;
        var log = Visit(chapter, Campaign(), () => updates++, 0);
        Expect(log.Contains("잠겨") && updates == 0 && chapter.Step == 0, "열람증 없이 입장");
        foreach (var (step, verdict) in new (int, string?)[] { (-1, null), (1, "public"), (3, null), (4, "other"), (5, "sealed") })
        {
            bool rejected = false;
            try { chapter.Restore(step, verdict); }
            catch (InvalidDataException) { rejected = true; }
            Expect(rejected && chapter.Step == 0 && chapter.Verdict == null, "잘못된 복원이 진행값을 변경");
        }
    }

    private static void ChapterRoute(ReportTarget recipient, string verdict)
    {
        var main = Campaign(recipient);
        var chapter = new ChapterTwoProgress();
        var checkpoints = new List<(int, string?)>();
        void Saved() => checkpoints.Add((chapter.Step, chapter.Verdict));
        bool crown = recipient == ReportTarget.Crown;
        string first = crown ? "archive" : "canal", second = crown ? "canal" : "archive";
        int firstAnswer = crown ? 2 : 3, secondAnswer = crown ? 3 : 2;
        Expect(!chapter.CollectEvidence(recipient, second) && !chapter.Decide(verdict) && !chapter.CorrectNotice(), "선행 장면 검사");
        using var text = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "chapter2.ko.json")));
        string Scene(string key) => text.RootElement.GetProperty("scenes").GetProperty(key).GetString()!;
        string Puzzle(string id, string field) => text.RootElement.GetProperty(id).GetProperty(field).GetString()!;
        var wrong = Visit(chapter, main, Saved, 1, 0);
        Expect(wrong.Contains(Scene(crown ? "entryCrown" : "entryFamily")) && wrong.Contains(Puzzle(first, "retry")) &&
            chapter.Step == 0 && checkpoints.Count == 0, "첫 증거 오답·취소 처리");
        Visit(chapter, main, Saved, firstAnswer, 0);
        Expect(chapter.Step == 1 && !chapter.CollectEvidence(recipient, first), "첫 증거 반복 수집");
        var testimony = Visit(chapter, main, Saved, secondAnswer, 1, 0, 0);
        Expect(chapter.Step == 2 && chapter.Verdict == null && testimony.Contains(Puzzle(second, "success")) &&
            checkpoints.Count == 2, "증언 처리 취소가 기록됨");
        int choice = verdict == "public" ? 1 : 2;
        Visit(chapter, main, Saved, choice, 1, 1, 0);
        Expect(chapter.Step == 3 && chapter.Verdict == verdict && checkpoints.Count == 3, "증언 확정·공고 오답");
        string completion = Visit(chapter, main, Saved, 2, 0);
        string epilogue = Scene(verdict == "public" ? "afterPublic" : "afterSealed");
        string otherEpilogue = Scene(verdict == "public" ? "afterSealed" : "afterPublic");
        Expect(completion.Contains(epilogue) && !completion.Contains(otherEpilogue), "선택한 후일담");
        var visitAgain = Visit(chapter, main, Saved, 0);
        Expect(chapter.Step == 4 && chapter.Verdict == verdict && main.PermitCount == 1 &&
            checkpoints.SequenceEqual(new (int, string?)[] { (1,null),(2,null),(3,verdict),(4,verdict) }) &&
            visitAgain.Contains(epilogue) && !chapter.CorrectNotice(), "완료 재방문 중복 체크포인트 또는 보상");
    }
}
