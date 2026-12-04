using System.Text.Json;

namespace TeamRpg;

internal sealed record GuideDialogue(string Question, string Answer, string Readback, string Confirmed);

internal sealed record ChapterThreeText(string Title, Dictionary<string, string> Scenes,
    Dictionary<string, EvidencePuzzle> Puzzles, Dictionary<string, GuideDialogue> Consent)
{
    public static ChapterThreeText Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "chapter3.ko.json");
        using var file = File.OpenRead(path);
        return JsonSerializer.Deserialize<ChapterThreeText>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("제3장 원정 기록을 읽을 수 없습니다.");
    }
}

internal static class ChapterThreeConsole
{
    private static readonly string[] Scopes = { "public", "family", "private" };

    private static int Choose(params string[] options)
    {
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"{i + 1}. {options[i]}");
        Console.WriteLine("0. 정착지로 돌아가기");
        while (true)
        {
            Console.Write("선택: ");
            if (int.TryParse(Console.ReadLine() ?? throw new EndOfStreamException(), out int choice)
                && choice >= 0 && choice <= options.Length)
                return choice;
            Console.WriteLine("화면에 표시된 번호를 입력하세요.");
        }
    }

    public static void WriteJournal(ChapterThreeProgress progress, ChapterTwoProgress previous)
    {
        string? route = ChapterThreeProgress.RouteFor(previous.Step, previous.Verdict);
        if (route == null)
        {
            Console.WriteLine("[제3장] 전멸 공고를 정정하면 길잡이 수색을 시작할 수 있다.");
            return;
        }
        string goal = progress.Step switch
        {
            0 when route == "family" => "나루와 가족들의 옆길에서 표식을 맞춰 보자.",
            0 => "관리인과 제한 통행 수문에서 물때 신호를 확인하자.",
            1 => "수로의 같은 소리에 다른 박자로 응답해 생존 신호를 가려내자.",
            2 => "길잡이와 동료들의 응답을 듣고, 안에서 열 수 있는 길을 찾자.",
            3 => "구조한 길잡이에게 누구에게 어떤 소식을 전해도 되는지 직접 묻자.",
            4 => $"길잡이의 응답 확인 · {ScopeLabel(progress.GuideConsent)}. 주소·동명인·다른 대원의 신원은 전달하지 않는다.",
            _ => throw new InvalidDataException("제3장의 조사 단계를 확인할 수 없습니다.")
        };
        Console.WriteLine($"[제3장 · 이름 없는 길잡이] {goal}");
    }

    private static string ScopeLabel(string? scope) => scope switch
    {
        "public" => "정착지 점호에서 선택명 ‘여울’만 한 번 호명, 왕실에는 인원만 보고",
        "family" => "누나 나루에게만 귀환 사실을 전하고 왕실에는 인원만 보고. 공개 호명 없음",
        "private" => "왕실의 익명 귀환 인원에만 포함. 가족 통지와 공개 호명 없음",
        _ => throw new InvalidDataException("길잡이의 응답을 확인할 수 없습니다.")
    };

    public static void Open(ChapterThreeProgress progress, ChapterTwoProgress previous,
        ReportTarget? firstReport, Action checkpoint)
    {
        string? route = ChapterThreeProgress.RouteFor(previous.Step, previous.Verdict);
        WriteJournal(progress, previous);
        if (route == null || firstReport == null)
        {
            Choose();
            return;
        }

        var story = ChapterThreeText.Load();
        Console.WriteLine($"\n{story.Title}");
        if (progress.Step == 0)
            Console.WriteLine(story.Scenes[route == "family" ? "entryPublic" : "entrySealed"]);

        while (progress.Step < 3)
        {
            string puzzleKey = progress.Step switch
            {
                0 => route == "family" ? "sidepath" : "sluice",
                1 => "signal",
                _ => "rescue"
            };
            var puzzle = story.Puzzles[puzzleKey];
            Console.WriteLine($"\n{puzzle.Clue}");
            int choice = Choose(puzzle.Options);
            if (choice == 0) return;
            if (choice != puzzle.Correct)
            {
                Console.WriteLine(puzzle.Retry);
                continue;
            }
            bool advanced = progress.Step switch
            {
                0 => progress.EnterRoute(previous.Step, previous.Verdict, route),
                1 => progress.ConfirmGuide(),
                _ => progress.RescueGuide()
            };
            if (!advanced) throw new InvalidOperationException("수색 진행 상태를 확인할 수 없습니다.");
            Console.WriteLine(puzzle.Success);
            if (progress.Step == 3) Console.WriteLine(story.Scenes["rescueComplete"]);
            checkpoint();
        }

        if (progress.Step == 3)
        {
            if (!AskAndReadBack(progress, story, firstReport.Value, previous.Verdict!))
                return;
            Console.WriteLine($"[제3장 완료] {story.Scenes["completion"]}");
            checkpoint();
        }
        else
        {
            Console.WriteLine(story.Consent[progress.GuideConsent!].Confirmed);
            Console.WriteLine($"[제3장 완료] {story.Scenes["completion"]}");
        }
        Choose();
    }

    private static bool AskAndReadBack(ChapterThreeProgress progress, ChapterThreeText story,
        ReportTarget firstReport, string verdict)
    {
        string scope = ChapterThreeProgress.ConsentFor(firstReport, verdict)
            ?? throw new InvalidDataException("길잡이에게 전달할 원정 기록을 확인할 수 없습니다.");
        var dialogue = story.Consent[scope];
        Console.WriteLine(story.Scenes["consentIntro"]);
        if (Choose(dialogue.Question) == 0) return false;
        if (progress.AskGuide(firstReport, verdict) != scope)
            throw new InvalidOperationException("길잡이의 응답을 확인할 수 없습니다.");
        Console.WriteLine(dialogue.Answer);
        while (true)
        {
            Console.WriteLine("방금 들은 말을 요약해 길잡이에게 확인받는다.");
            int answer = Choose("정착지 점호에서 본인이 고른 이름만 한 번 부른다",
                "누나 나루에게만 개별 귀환 사실을 전한다", "왕실에 익명 인원만 보고하고 개별 통지는 하지 않는다");
            if (answer == 0)
            {
                progress.CancelQuestion();
                return false;
            }
            if (progress.ConfirmConsent(Scopes[answer - 1]))
            {
                Console.WriteLine(dialogue.Readback);
                Console.WriteLine(dialogue.Confirmed);
                return true;
            }
            Console.WriteLine("길잡이가 고개를 젓는다. 아직 어느 누구에게도 전달하기로 확정하지 않았다.");
            Console.WriteLine(dialogue.Answer);
        }
    }
}
