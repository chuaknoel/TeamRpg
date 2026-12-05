using System.Text.Json;

namespace TeamRpg;

internal sealed record GuideDialogue(string Question, string Answer, string Readback, string Confirmed);

internal sealed record ChapterThreeText(string Title, Dictionary<string, string> Scenes,
    Dictionary<string, EvidencePuzzle> Puzzles, Dictionary<string, GuideDialogue> Consent)
{
    public static ChapterThreeText Load()
    {
        string path = Dialogue.Asset("chapter3.ko.json");
        using var file = GameContentPath.Open(path);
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
        Console.WriteLine(Dialogue.Text("chapter3.01"));
        while (true)
        {
            Console.Write("선택: ");
            if (int.TryParse(Screen.ReadChoice() ?? throw new EndOfStreamException(), out int choice)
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
            Console.WriteLine(Dialogue.Text("chapter3.02"));
            return;
        }
        string goal = progress.Step switch
        {
            0 when route == "family" => Dialogue.Text("chapter3.03"),
            0 => Dialogue.Text("chapter3.04"),
            1 => Dialogue.Text("chapter3.05"),
            2 => Dialogue.Text("chapter3.06"),
            3 => Dialogue.Text("chapter3.07"),
            4 => $"길잡이의 응답 확인 · {ScopeLabel(progress.GuideConsent)}. 주소·동명인·다른 대원의 신원은 전달하지 않는다.",
            _ => throw new InvalidDataException("제3장의 조사 단계를 확인할 수 없습니다.")
        };
        Console.WriteLine($"[제3장 · 이름 없는 길잡이] {goal}");
    }

    private static string ScopeLabel(string? scope) => scope switch
    {
        "public" => Dialogue.Text("chapter3.08"),
        "family" => Dialogue.Text("chapter3.09"),
        "private" => Dialogue.Text("chapter3.10"),
        _ => throw new InvalidDataException("길잡이의 응답을 확인할 수 없습니다.")
    };

    public static bool Open(ChapterThreeProgress progress, ChapterTwoProgress previous,
        ReportTarget? firstReport, Action checkpoint)
    {
        string? route = ChapterThreeProgress.RouteFor(previous.Step, previous.Verdict);
        WriteJournal(progress, previous);
        if (route == null || firstReport == null)
        {
            Choose();
            return false;
        }

        var story = ChapterThreeText.Load();
        Console.WriteLine($"\n{story.Title}");
        if (progress.Step == 0)
            Dialogue.Show($"chapter3.entry.{route}", story.Scenes[route == "family" ? "entryPublic" : "entrySealed"]);

        while (progress.Step < 3)
        {
            string puzzleKey = progress.Step switch
            {
                0 => route == "family" ? "sidepath" : "sluice",
                1 => "signal",
                _ => "rescue"
            };
            var puzzle = story.Puzzles[puzzleKey];
            Dialogue.Show($"chapter3.{puzzleKey}.clue", $"\n{puzzle.Clue}");
            int choice = OpeningCards.Choose(OpeningCards.Third(story, firstReport.Value, previous.Verdict!, progress.Step));
            if (choice == 0) return false;
            if (choice != puzzle.Correct)
            {
                Dialogue.Show($"chapter3.{puzzleKey}.retry", puzzle.Retry);
                continue;
            }
            bool advanced = progress.Step switch
            {
                0 => progress.EnterRoute(previous.Step, previous.Verdict, route),
                1 => progress.ConfirmGuide(),
                _ => progress.RescueGuide()
            };
            if (!advanced) throw new InvalidOperationException("수색 진행 상태를 확인할 수 없습니다.");
            Dialogue.Show($"chapter3.{puzzleKey}.success", puzzle.Success);
            if (progress.Step == 3) Dialogue.Show("chapter3.rescueComplete", story.Scenes["rescueComplete"]);
            checkpoint();
        }

        if (progress.Step == 3)
        {
            if (!AskAndReadBack(progress, story, firstReport.Value, previous.Verdict!))
                return false;
            Dialogue.Show("chapter3.completion", $"[제3장 완료] {story.Scenes["completion"]}");
            checkpoint();
        }
        else
        {
            Dialogue.Show($"chapter3.consent.{progress.GuideConsent}.confirmed", story.Consent[progress.GuideConsent!].Confirmed);
            Dialogue.Show("chapter3.completion", $"[제3장 완료] {story.Scenes["completion"]}");
            OpeningCards.Choose(OpeningCards.Third(story, firstReport.Value, previous.Verdict!, 4));
            return false;
        }
        string next = "제4장 · " + SeasonCatalog.Load()[4].Title;
        return Screen.ContinueToChapter(next, () => FieldCard.OpenOpening(
            OpeningCards.Third(story, firstReport.Value, previous.Verdict!, 4) with { Enter = next }));
    }

    private static bool AskAndReadBack(ChapterThreeProgress progress, ChapterThreeText story,
        ReportTarget firstReport, string verdict)
    {
        string scope = ChapterThreeProgress.ConsentFor(firstReport, verdict)
            ?? throw new InvalidDataException("길잡이에게 전달할 원정 기록을 확인할 수 없습니다.");
        var dialogue = story.Consent[scope];
        Dialogue.Show("chapter3.consentIntro", story.Scenes["consentIntro"]);
        if (OpeningCards.Choose(OpeningCards.Third(story, firstReport, verdict, 3)) == 0) return false;
        if (progress.AskGuide(firstReport, verdict) != scope)
            throw new InvalidOperationException("길잡이의 응답을 확인할 수 없습니다.");
        Dialogue.Show($"chapter3.consent.{scope}.answer", dialogue.Answer);
        while (true)
        {
            Console.WriteLine(Dialogue.Text("chapter3.11"));
            var readback = new OpeningCard("readback", [dialogue.Answer],
                [Dialogue.Text("chapter3.12"), Dialogue.Text("chapter3.13"), Dialogue.Text("chapter3.14")], OpeningCards.Return);
            int answer = OpeningCards.Choose(readback);
            if (answer == 0)
            {
                progress.CancelQuestion();
                return false;
            }
            if (progress.ConfirmConsent(Scopes[answer - 1]))
            {
                Dialogue.Show($"chapter3.consent.{scope}.readback", dialogue.Readback);
                Dialogue.Show($"chapter3.consent.{scope}.confirmed", dialogue.Confirmed);
                return true;
            }
            Console.WriteLine(Dialogue.Text("chapter3.15"));
            Dialogue.Show($"chapter3.consent.{scope}.answer", dialogue.Answer);
        }
    }
}
