namespace TeamRpg;

internal sealed record OpeningCard(string Site, string[] Lines, string[] Choices, string? Back)
{
    internal string? Goal { get; init; }
    internal string? Enter { get; init; }
}

internal static class OpeningCards
{
    internal const string Return = "정착지로 돌아가기";
    internal const string Hint = "P. 장면 카드 열기";

    internal static string Read(OpeningCard card)
    {
        while (true)
        {
            var input = Screen.ReadChoice()?.Trim() ?? throw new EndOfStreamException();
            if (!string.Equals(input, "p", StringComparison.OrdinalIgnoreCase)) return input;
            FieldCard.OpenOpening(card);
            Console.Write("원래 선택으로 돌아왔습니다. 입력: ");
        }
    }

    internal static int Choose(OpeningCard card)
    {
        for (int i = 0; i < card.Choices.Length; i++) Console.WriteLine($"{i + 1}. {card.Choices[i]}");
        if (card.Back != null) Console.WriteLine($"0. {card.Back}");
        Console.WriteLine(Hint);
        while (true)
        {
            Console.Write("선택: ");
            if (int.TryParse(Read(card), out int choice) && choice >= 0 && choice <= card.Choices.Length) return choice;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    internal static OpeningCard First(string site, string[] lines, params string[] numbered)
        => new(site, lines, numbered.Where(c => !c.StartsWith("0. ")).Select(c => c[(c.IndexOf(". ") + 2)..]).ToArray(),
            numbered.FirstOrDefault(c => c.StartsWith("0. "))?[3..]);

    internal static OpeningCard FromSave(WorldCheckpoint world, string job)
    {
        var first = world.Recipient;
        if (world.Stage != CampaignStage.Completed)
        {
            var text = CampaignText.Load();
            return world.Stage switch
            {
                CampaignStage.Available => First("notice", [job == "육군 이등별" ? text.Scenes["notice"].Army : text.Scenes["notice"].Normal],
                    Dialogue.Text("campaign.08"), Dialogue.Text("campaign.09")),
                CampaignStage.Accepted => new(job == "육군 이등별" ? "duty-ledger" : "ledger",
                    [Dialogue.Text("campaign.02")], ["귀환 장부를 펼친다"], Return),
                CampaignStage.LedgerRead => new("approach", [Dialogue.Text("campaign.03")], ["쉬운 던전 조사를 시작한다"], Return),
                CampaignStage.TagFound => First("report", [Dialogue.Text("campaign.04")], Dialogue.Text("campaign.11"),
                    Dialogue.Text("campaign.12"), Dialogue.Text("campaign.13")),
                _ => throw new InvalidDataException("조사의 현재 단계를 확인할 수 없습니다.")
            };
        }
        if (world.ChapterTwoStep < 4) return Second(ChapterTwoText.Load(), first!.Value, world.ChapterTwoStep, world.ChapterTwoVerdict);
        return Third(ChapterThreeText.Load(), first!.Value, world.ChapterTwoVerdict!, world.ChapterThreeStep);
    }

    internal static OpeningCard Second(ChapterTwoText story, ReportTarget first, int step, string? verdict)
    {
        if (step < 2)
        {
            var site = ChapterTwoProgress.StationFor(first, step);
            var puzzle = story.GetPuzzle(site);
            return new(site, [puzzle.Clue], puzzle.Options, Return);
        }
        return step switch
        {
            2 => new("testimony", [story.Scenes["testimony"]], [Dialogue.Text("chapter2.07"), Dialogue.Text("chapter2.08")], Return),
            3 => new("correction", [story.Scenes[verdict == "public" ? "publicOutcome" : "sealedOutcome"], story.Scenes["correction"]],
                [Dialogue.Text("chapter2.14"), Dialogue.Text("chapter2.15"), Dialogue.Text("chapter2.16")], Return),
            _ => new("corrected", [story.Scenes[verdict == "public" ? "afterPublic" : "afterSealed"]], [], Return)
        };
    }

    internal static OpeningCard Third(ChapterThreeText story, ReportTarget first, string verdict, int step)
    {
        if (step < 3)
        {
            string site = step switch { 0 => verdict == "public" ? "sidepath" : "sluice", 1 => "signal", _ => "rescue" };
            var puzzle = story.Puzzles[site];
            return new(site, [puzzle.Clue], puzzle.Options, Return);
        }
        var dialogue = story.Consent[ChapterThreeProgress.ConsentFor(first, verdict)!];
        return step == 3 ? new("question", [story.Scenes["consentIntro"]], [dialogue.Question], Return)
            : new("returned", [dialogue.Confirmed, story.Scenes["completion"]], [], Return);
    }
}
