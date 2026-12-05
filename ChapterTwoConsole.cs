using System.Text.Json;

namespace TeamRpg;

internal sealed record EvidencePuzzle(string Clue, string[] Options, int Correct, string Success, string Retry);
internal sealed record ChapterTwoText(string Title, Dictionary<string, string> Scenes,
    EvidencePuzzle Archive, EvidencePuzzle Canal)
{
    public static ChapterTwoText Load()
    {
        string path = Dialogue.Asset("chapter2.ko.json");
        using var file = GameContentPath.Open(path);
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
            var line = Screen.ReadChoice() ?? throw new EndOfStreamException();
            if (int.TryParse(line, out int choice) && choice >= 0 && choice <= options.Length)
                return choice;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    public static bool Open(ChapterTwoProgress progress, CampaignProgress campaign, Action checkpoint)
    {
        if (campaign.Stage != CampaignStage.Completed || campaign.Recipient is not ReportTarget firstReport)
        {
            Console.WriteLine(Dialogue.Text("chapter2.01"));
            Choose(Dialogue.Text("chapter2.02"));
            return false;
        }

        var story = ChapterTwoText.Load();
        Console.WriteLine($"\n{story.Title}");
        if (progress.Step == 0)
            Dialogue.Show($"chapter2.entry.{firstReport}", story.Scenes[firstReport == ReportTarget.Crown ? "entryCrown" : "entryFamily"]);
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
                Console.WriteLine(station == "archive" ? Dialogue.Text("chapter2.03") : Dialogue.Text("chapter2.04"));
                Dialogue.Show($"chapter2.{station}.clue", puzzle.Clue);
                int answer = OpeningCards.Choose(OpeningCards.Second(story, firstReport, progress.Step, progress.Verdict));
                if (answer == 0) return false;
                if (answer != puzzle.Correct)
                {
                    Dialogue.Show($"chapter2.{station}.retry", puzzle.Retry);
                    continue;
                }
                if (progress.CollectEvidence(firstReport, station))
                {
                    checkpoint();
                    Dialogue.Show($"chapter2.{station}.success", $"[확보한 증거] {puzzle.Success}");
                }
            }
            else if (progress.Step == 2)
            {
                Dialogue.Show("chapter2.testimony", $"\n[수로 관리인의 증언]\n{story.Scenes["testimony"]}");
                int choice = OpeningCards.Choose(OpeningCards.Second(story, firstReport, 2, null));
                if (choice == 0) return false;
                string verdict = choice == 1 ? "public" : "sealed";
                Console.WriteLine(choice == 1 ? Dialogue.Text("chapter2.09") :
                    Dialogue.Text("chapter2.10"));
                var confirm = new OpeningCard("testimony", [Dialogue.Text(choice == 1 ? "chapter2.09" : "chapter2.10")],
                    [Dialogue.Text("chapter2.12")], Dialogue.Text("chapter2.11"));
                if (OpeningCards.Choose(confirm) == 1 && progress.Decide(verdict))
                    checkpoint();
            }
            else if (progress.Step == 3)
            {
                Dialogue.Show($"chapter2.outcome.{progress.Verdict}", story.Scenes[progress.Verdict == "public" ? "publicOutcome" : "sealedOutcome"]);
                Dialogue.Show("chapter2.correction", $"\n[정착지 공고판] {story.Scenes["correction"]}");
                int choice = OpeningCards.Choose(OpeningCards.Second(story, firstReport, 3, progress.Verdict));
                if (choice == 0) return false;
                if (choice != 2)
                {
                    Console.WriteLine(Dialogue.Text("chapter2.17"));
                    continue;
                }
                if (progress.CorrectNotice())
                {
                    ShowEpilogue(story, progress.Verdict);
                    checkpoint();
                    const string next = "제3장 · 이름 없는 길잡이";
                    return Screen.ContinueToChapter(next, () => FieldCard.OpenOpening(
                        OpeningCards.Second(story, firstReport, 4, progress.Verdict) with { Enter = next }));
                }
            }
            else
            {
                ShowEpilogue(story, progress.Verdict);
                OpeningCards.Choose(OpeningCards.Second(story, firstReport, 4, progress.Verdict));
                return false;
            }
        }
    }

    private static void ShowEpilogue(ChapterTwoText story, string? verdict)
    {
        Console.WriteLine(verdict == "public" ? Dialogue.Text("chapter2.20") : Dialogue.Text("chapter2.21"));
        Dialogue.Show($"chapter2.after.{verdict}", story.Scenes[verdict == "public" ? "afterPublic" : "afterSealed"]);
    }
}
