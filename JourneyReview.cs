using System.Text;
using System.Text.Json;

namespace TeamRpg;

internal static class JourneyReview
{
    private sealed record Entry(string Title, string Body, SeasonLine[] Details);
    private static readonly Lazy<Entry[]> entries = new(() =>
    {
        using var data = GameContentPath.Open(Dialogue.Asset("recap.ko.json"));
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
        string[] labels = entries.Value.Take(complete).Select((entry, i) => $"{i + 1}. {entry.Title}").ToArray();
        var (columns, pageSize, cellWidth) = ListLayout(labels);
        int pages = Math.Max(1, (complete + pageSize - 1) / pageSize);
        int page = 0;
        int chapter = 0;
        string? detailError = null;
        while (true)
        {
            if (chapter == 0)
            {
                Console.WriteLine("\n[지나온 장 회고]");
                if (complete == 0) Console.WriteLine("첫 보고를 마치면 이곳에서 돌아볼 수 있습니다.");
                int end = Math.Min(complete, (page + 1) * pageSize);
                for (int i = page * pageSize; i < end; i += columns)
                {
                    string row = labels[i];
                    if (columns == 2 && i + 1 < end)
                        row += new string(' ', cellWidth - DisplayWidth(row) + 2) + labels[i + 1];
                    Console.WriteLine(row);
                }
                if (pages > 1)
                {
                    string previous = page > 0 ? " · P 이전" : "";
                    string next = page + 1 < pages ? " · N 다음" : "";
                    Console.WriteLine($"목록 {page + 1}/{pages}쪽{previous}{next}");
                }
            }
            else ShowChapter(chapter, facts, season);
            if (detailError != null)
            {
                Console.WriteLine($"{detailError} · 1~{complete}장");
                Console.WriteLine("L 목록 · 0. 정착지로 돌아가기 (Esc)");
                detailError = null;
            }
            else
            {
                if (complete > 0) Console.WriteLine($"장 번호 1~{complete} · L 목록");
                Console.WriteLine("0. 정착지로 돌아가기 (Esc)");
            }
            while (true)
            {
                Console.Write("선택: ");
                string? choice = Screen.ReadBackableChoice()?.Trim().ToUpperInvariant();
                if (choice == null || choice == "0") return;
                if (choice == "S") { PlaySettings.Open(); break; }
                if (choice == "L") { chapter = 0; break; }
                if (chapter == 0 && choice == "N" && page + 1 < pages) { page++; break; }
                if (chapter == 0 && choice == "P" && page > 0) { page--; break; }
                bool numeric = int.TryParse(choice, out int number);
                if (numeric && number >= 1 && number <= complete)
                {
                    chapter = number;
                    page = (number - 1) / pageSize;
                    break;
                }
                if (complete == 0) Console.WriteLine("열린 장이 없습니다. 첫 보고를 마친 뒤 읽을 수 있습니다. 0/Esc 정착지");
                else
                {
                    string reason = numeric && number > complete && number <= entries.Value.Length
                        ? $"제{number}장은 마친 뒤 열립니다." : "표시된 번호나 명령을 입력하세요.";
                    if (chapter > 0)
                    {
                        detailError = reason;
                        break;
                    }
                    string where = pages > 1 ? $"이 쪽 {page * pageSize + 1}~{Math.Min(complete, (page + 1) * pageSize)}장" : "회고 목록";
                    Console.WriteLine($"{reason} {where} · 열린 장 1~{complete} · L 목록 · 0/Esc 정착지");
                }
            }
        }
    }

    // 한글 제목을 콘솔 셀로 잰다. 다른 비ASCII 글자도 두 칸으로 잡아서 다음 열과 겹치지 않게 한다.
    private static int DisplayWidth(string text) => text.EnumerateRunes().Sum(rune => rune.IsAscii ? 1 : 2);

    private static (int Columns, int PageSize, int CellWidth) ListLayout(string[] labels)
    {
        int width = Console.IsOutputRedirected ? 80 : Console.WindowWidth;
        int height = Console.IsOutputRedirected ? 24 : Console.WindowHeight;
        if (width <= 1) width = 80;
        if (height <= 0) height = 24;
        int cellWidth = labels.Select(DisplayWidth).DefaultIfEmpty(1).Max();
        int usableWidth = width - 1;
        int linesPerRow = (cellWidth + usableWidth - 1) / usableWidth;
        int rows = Math.Max(1, (height - 7) / linesPerRow);
        int columns = labels.Length > rows && cellWidth * 2 + 2 <= usableWidth ? 2 : 1;
        return (columns, columns * rows, cellWidth);
    }

    private static void ShowChapter(int number, Dictionary<string, string> facts, SeasonJourney season)
    {
        var entry = entries.Value[number - 1];
        Console.WriteLine($"\n[제{number}장 · {entry.Title}]");
        Dialogue.Show($"recap.{number}", entry.Body);
        for (int i = 0; i < entry.Details.Length; i++)
            if (entry.Details[i].Matches(facts))
                Dialogue.Show($"recap.{number}.{i}", entry.Details[i].Text);
        if (season.State?.Chapter == number && MainEnding.For(season.State) is {} ending)
            Console.WriteLine($"기록한 결말 · 〈{ending.Title}〉\n{ending.Recap}");
    }
}
