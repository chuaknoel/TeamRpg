using System.Text.Json;

namespace TeamRpg;

internal sealed record EvidencePuzzle(string Clue, string[] Options, int Correct, string Success, string Retry);
internal sealed record ChapterTwoText(string Title, Dictionary<string, string> Scenes,
    EvidencePuzzle Archive, EvidencePuzzle Canal)
{
    public static ChapterTwoText Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "chapter2.ko.json");
        using var file = File.OpenRead(path);
        return JsonSerializer.Deserialize<ChapterTwoText>(file, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("두 번째 장 콘텐츠를 읽을 수 없습니다.");
    }

    public EvidencePuzzle GetPuzzle(string station) => station == "archive" ? Archive : Canal;
}

internal static class ChapterTwoConsole
{
    private static int Choose(string back, params string[] options)
    {
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"{i + 1}. {options[i]}");
        Console.WriteLine($"0. {back}");
        while (true)
        {
            Console.Write("선택: ");
            var line = Console.ReadLine() ?? throw new EndOfStreamException();
            if (int.TryParse(line, out int choice) && choice >= 0 && choice <= options.Length)
                return choice;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    public static void Open(ChapterTwoProgress progress, CampaignProgress campaign, Action checkpoint)
    {
        if (campaign.Stage != CampaignStage.Completed || campaign.Recipient is not ReportTarget firstReport)
        {
            Console.WriteLine("서고의 문은 잠겨 있다. 정착지에서 ‘마지막 점호’를 마치고 서고 열람증을 받아 오자.");
            Choose("정착지로 돌아가기");
            return;
        }

        var story = ChapterTwoText.Load();
        Console.WriteLine($"\n{story.Title}");
        if (progress.Step == 0)
            Console.WriteLine(story.Scenes[firstReport == ReportTarget.Crown ? "entryCrown" : "entryFamily"]);
        for (int i = 0; i < Math.Min(progress.Step, 2); i++)
        {
            var station = ChapterTwoProgress.StationFor(firstReport, i);
            Console.WriteLine($"[확보한 증거] {story.GetPuzzle(station).Success}");
        }

        while (true)
        {
            if (progress.Step < 2)
            {
                var station = ChapterTwoProgress.StationFor(firstReport, progress.Step);
                var puzzle = story.GetPuzzle(station);
                Console.WriteLine(station == "archive" ? "\n[왕실 서고 · 필적 대조]" : "\n[메아리 수로 · 소리 대조]");
                Console.WriteLine(puzzle.Clue);
                int answer = Choose("정착지로 돌아가기", puzzle.Options);
                if (answer == 0) return;
                if (answer != puzzle.Correct)
                {
                    Console.WriteLine(puzzle.Retry);
                    continue;
                }
                if (progress.CollectEvidence(firstReport, station))
                {
                    checkpoint();
                    Console.WriteLine($"[확보한 증거] {puzzle.Success}");
                }
            }
            else if (progress.Step == 2)
            {
                Console.WriteLine($"\n[수로 관리인의 증언]\n{story.Scenes["testimony"]}");
                int choice = Choose("정착지로 돌아가기", "가족들 앞에서 증언을 공개한다", "증언을 밀봉해 관리인과 수색대에 맡긴다");
                if (choice == 0) return;
                string verdict = choice == 1 ? "public" : "sealed";
                Console.WriteLine(choice == 1 ? "현장에서 낭독하면 가족들은 듣지만 검문소는 닫힌다." :
                    "밀봉하면 관리인이 제한 통행을 허가한다. 가족은 아직 내용을 들을 수 없다.");
                if (Choose("취소하고 다시 선택", "이 방식으로 증언을 남긴다") == 1 && progress.Decide(verdict))
                    checkpoint();
            }
            else if (progress.Step == 3)
            {
                Console.WriteLine(story.Scenes[progress.Verdict == "public" ? "publicOutcome" : "sealedOutcome"]);
                Console.WriteLine($"\n[정착지 공고판] {story.Scenes["correction"]}");
                int choice = Choose("정착지로 돌아가기", "같은 목소리가 두 번 들렸으니 전원 생존으로 고친다",
                    "8일과 13일 자료와 물 빠진 뒤 남은 표식을 근거로, 생사 미확인·수색 재개를 공고한다",
                    "13호라는 번호가 같으니 뒤에 남은 표식도 옛 기록으로 처리한다");
                if (choice == 0) return;
                if (choice != 2)
                {
                    Console.WriteLine("소리만으로는 생사를 단정할 수 없다. 원본 검침 날짜와 새로 새긴 표식을 함께 보자.");
                    continue;
                }
                if (progress.CorrectNotice())
                {
                    ShowEpilogue(story, progress.Verdict);
                    checkpoint();
                    Choose("정착지로 돌아가기");
                    return;
                }
            }
            else
            {
                ShowEpilogue(story, progress.Verdict);
                Choose("정착지로 돌아가기");
                return;
            }
        }
    }

    private static void ShowEpilogue(ChapterTwoText story, string? verdict)
    {
        Console.WriteLine(verdict == "public" ? "\n[제2장 완료 · 증언 공개]" : "\n[제2장 완료 · 증언 밀봉]");
        Console.WriteLine(story.Scenes[verdict == "public" ? "afterPublic" : "afterSealed"]);
    }
}
