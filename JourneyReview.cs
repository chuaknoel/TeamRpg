using System.Text.Json;

namespace TeamRpg;

internal static class JourneyReview
{
    private sealed record Entry(string Title, string Body, SeasonLine[] Details);
    private static readonly Lazy<Entry[]> entries = new(() =>
    {
        using var data = File.OpenRead(Dialogue.Asset("recap.ko.json"));
        return JsonSerializer.Deserialize<Entry[]>(data, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("recap.ko.json에서 장별 회고를 읽을 수 없습니다.");
    });

    internal static Dictionary<string,string> Facts(CampaignProgress campaign, ChapterTwoProgress two, ChapterThreeProgress three, SeasonJourney season)
    {
        var facts = new Dictionary<string, string>(season.State?.Facts ?? new());
        if (campaign.Recipient is ReportTarget target) facts["first"] = target == ReportTarget.Crown ? "crown" : "family";
        if (two.Verdict != null) facts["verdict"] = two.Verdict;
        if (three.GuideConsent != null) facts["guide"] = three.GuideConsent;
        return facts;
    }

    internal static int Completed(CampaignProgress campaign, ChapterTwoProgress two, ChapterThreeProgress three, SeasonJourney season)
        => CompletedAt(campaign.Stage, two.Step, three.Step, season.State);

    internal static int CompletedAt(CampaignStage first, int second, int third, SeasonState? state)
    {
        if (state != null)
            return state.Facts.GetValueOrDefault($"c{state.Chapter}.done") == "yes" ? state.Chapter : state.Chapter - 1;
        if (third == 4) return 3;
        if (second == 4) return 2;
        return first == CampaignStage.Completed ? 1 : 0;
    }

    internal static void Open(CampaignProgress campaign, ChapterTwoProgress two, ChapterThreeProgress three, SeasonJourney season)
    {
        var facts = Facts(campaign, two, three, season);
        int complete = Math.Min(entries.Value.Length, Completed(campaign, two, three, season));
        while (true)
        {
            Console.WriteLine("\n[지나온 장 회고]");
            if (complete == 0) Console.WriteLine("첫 보고를 마치면 이곳에서 돌아볼 수 있습니다.");
            for (int i = 0; i < complete; i++) Console.WriteLine($"{i + 1}. {entries.Value[i].Title}");
            Console.WriteLine("0. 정착지로 돌아가기");
            Console.Write("선택: ");
            string? choice = Screen.ReadChoice();
            if (choice == null || choice == "0") return;
            if (!int.TryParse(choice, out int number) || number < 1 || number > complete) continue;
            var entry = entries.Value[number - 1];
            Dialogue.Show($"recap.{number}", entry.Body);
            for (int i = 0; i < entry.Details.Length; i++)
                if (entry.Details[i].Matches(facts))
                    Dialogue.Show($"recap.{number}.{i}", entry.Details[i].Text);
        }
    }
}
