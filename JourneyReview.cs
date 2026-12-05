using System.Text.Json;

namespace TeamRpg;

internal static class JourneyReview
{
    private sealed record Entry(string Title, string Body, SeasonLine[] Details);
    private static readonly Lazy<Entry[]> entries = new(() =>
    {
        using var data = File.OpenRead(Dialogue.Asset("recap.ko.json"));
        var list = JsonSerializer.Deserialize<List<Entry>>(data, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (list == null || list.Count < 3) throw new InvalidDataException("recap.ko.json · 초기 장 회고가 없습니다.");
        var books = SeasonCatalog.Load();
        foreach (var book in books.Values.OrderBy(book => book.Number))
        {
            if (book.Number <= list.Count)
            {
                if (list[book.Number - 1]?.Title != book.Title || book.Review != null)
                    throw new InvalidDataException($"{book.Number}장 · 회고 제목이나 중복 원고를 확인하세요.");
            }
            else if (book.Review is {} review)
                list.Add(new Entry(book.Title, review.Body, review.Details));
            else throw new InvalidDataException($"{book.Number}장 · 회고 원고가 없습니다.");
        }
        if (list.Count != books.Keys.Max() || list.Any(entry => entry == null || string.IsNullOrWhiteSpace(entry.Title) ||
            string.IsNullOrWhiteSpace(entry.Body) || entry.Details == null || entry.Details.Any(line =>
                line == null || string.IsNullOrWhiteSpace(line.Text) || line.When == null || line.Unless == null ||
                line.When.Any(p => !SeasonCatalog.IsConditionDefined(p.Key, p.Value, false)) ||
                line.Unless.Any(p => !SeasonCatalog.IsConditionDefined(p.Key, p.Value, true)))))
            throw new InvalidDataException("장별 회고 본문과 표시 조건을 확인하세요.");
        return list.ToArray();
    });
    internal static void Validate() => _ = entries.Value;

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
            if (season.State?.Chapter == number && MainEnding.For(season.State) is {} ending)
                Console.WriteLine($"기록한 결말 · 〈{ending.Title}〉\n{ending.Recap}");
        }
    }
}
