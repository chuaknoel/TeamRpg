using System.Text.Json;

namespace TeamRpg;

internal sealed record CampaignScene(string Normal, string Army);
internal sealed record LoreEntry(string Title, string Body, int MinStage);
internal sealed record CampaignText(string Title, Dictionary<string, CampaignScene> Scenes,
    Dictionary<string, string> Origins, LoreEntry[] Lore)
{
    public static CampaignText Load()
    {
        string path = Dialogue.Asset("campaign.ko.json");
        using var stream = GameContentPath.Open(path);
        return JsonSerializer.Deserialize<CampaignText>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("첫 장 콘텐츠를 읽을 수 없습니다.");
    }
}

internal sealed class CampaignConsole
{
    internal CampaignProgress Progress { get; }
    internal FieldCasebook Casebook { get; }
    private readonly Action checkpoint;
    private readonly CampaignText text;
    private readonly string job;
    private string cardSite = "notice";
    private string[] cardLines = [];

    internal CampaignConsole(CampaignText text, string job, CampaignProgress progress, FieldCasebook casebook, Action checkpoint)
    {
        this.text = text;
        this.job = job;
        Progress = progress;
        Casebook = casebook;
        this.checkpoint = checkpoint;
    }

    private string Goal => Progress.Stage switch
    {
        CampaignStage.Available => Dialogue.Text("campaign.01"),
        CampaignStage.Accepted => Dialogue.Text("campaign.02"),
        CampaignStage.LedgerRead => Dialogue.Text("campaign.03"),
        CampaignStage.TagFound => Dialogue.Text("campaign.04"),
        CampaignStage.Completed => $"제1장 완료 · 보고처 {RecipientName} · 서고 열람증 {Progress.PermitCount}개",
        _ => throw new InvalidOperationException("알 수 없는 조사 단계입니다.")
    };

    private string RecipientName => Progress.Recipient == ReportTarget.Crown ? Dialogue.Text("campaign.05") : Dialogue.Text("campaign.06");

    private void ShowScene(string key)
    {
        var scene = text.Scenes[key];
        bool army = job == "육군 이등별";
        cardSite = key switch
        {
            "ledger" when army => "duty-ledger",
            "epilogueCrown" => "crown",
            "epilogueFamily" => "family",
            _ => key
        };
        cardLines = [army ? scene.Army : scene.Normal];
        Dialogue.Show($"campaign.{key}.{(army ? "army" : "normal")}", cardLines[0]);
    }

    private string Choose(string goal, params string[] options)
    {
        while (true)
        {
            foreach (string option in options)
                Console.WriteLine(option);
            Console.WriteLine(OpeningCards.Hint);
            Console.Write("선택: ");
            string answer = OpeningCards.Read(OpeningCards.First(cardSite, cardLines, options) with { Goal = goal });
            if (options.Any(option => option.StartsWith(answer + ". ", StringComparison.Ordinal)))
                return answer;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    private void Continue()
    {
        Console.WriteLine(Dialogue.Text("campaign.07"));
        Console.WriteLine(OpeningCards.Hint);
        OpeningCards.Read(new(cardSite, cardLines, [], null) { Goal = Goal, Enter = "돌아가기" });
    }

    public void VisitContact(bool clear = true)
    {
        if (clear) Screen.Clear();
        Console.WriteLine(text.Title);
        cardSite = Progress.Stage == CampaignStage.TagFound ? "report" : "contact";
        cardLines = [Goal];
        switch (Progress.Stage)
        {
            case CampaignStage.Available:
                ShowScene("notice");
                if (Choose(Goal, Dialogue.Text("campaign.08"), Dialogue.Text("campaign.09")) == "1")
                {
                    Progress.Accept();
                    checkpoint();
                    Console.WriteLine(Dialogue.Text("campaign.10"));
                }
                break;
            case CampaignStage.TagFound:
                var choice = Choose(Goal, Dialogue.Text("campaign.11"), Dialogue.Text("campaign.12"), Dialogue.Text("campaign.13"));
                if (choice != "0")
                {
                    var target = choice == "1" ? ReportTarget.Crown : ReportTarget.Family;
                    ShowScene(target == ReportTarget.Crown ? "crown" : "family");
                    if (Choose(Goal, Dialogue.Text("campaign.14"), Dialogue.Text("campaign.15")) == "1" && Progress.Report(target))
                    {
                        checkpoint();
                        ShowScene(target == ReportTarget.Crown ? "epilogueCrown" : "epilogueFamily");
                        Console.WriteLine("제2장 · 두 가지 필체가 열렸습니다. 정착지 12번에서 첫 증거를 확인하세요.");
                    }
                }
                break;
            case CampaignStage.Completed:
                ShowScene(Progress.Recipient == ReportTarget.Crown ? "epilogueCrown" : "epilogueFamily");
                break;
        }
        Console.WriteLine(Goal);
        Continue();
    }

    public void VisitLedger()
    {
        Screen.Clear();
        Console.WriteLine(Dialogue.Text("campaign.16"));
        cardSite = "ledger";
        cardLines = [Dialogue.Text("campaign.17")];
        if (Progress.Stage != CampaignStage.Available)
        {
            ShowScene("ledger");
            if (Progress.ReadLedger())
                checkpoint();
            Dialogue.Show($"campaign.origin.{job}", text.Origins[job]);
            cardLines = [..cardLines, text.Origins[job]];
        }
        else
            Console.WriteLine(Dialogue.Text("campaign.17"));
        Console.WriteLine(Goal);
        Continue();
    }

    public void OnEasyVictory()
    {
        if (Progress.Stage != CampaignStage.LedgerRead)
            return;
        cardSite = "site";
        cardLines = [Dialogue.Text("campaign.18")];
        Console.WriteLine(Dialogue.Text("campaign.18"));
        if (Choose(Goal, Dialogue.Text("campaign.19"), Dialogue.Text("campaign.20")) == "1"
            && Progress.InspectSite(true))
        {
            checkpoint();
            ShowScene("site");
            Console.WriteLine(Dialogue.Text("campaign.21"));
        }
        Console.WriteLine(Goal);
        Continue();
    }

    public void OpenJournal(string currentGoal, string nextChapterGoal, Action writeRescueJournal)
    {
        while (true)
        {
            Screen.Clear();
            Console.WriteLine($"야전수첩 · {text.Title}");
            Console.WriteLine($"현재 목표 · {currentGoal}");
            Console.WriteLine("정착지에서 12번으로 이어가기\n");
            string firstChapter = Progress.Stage == CampaignStage.Completed ? "제1장 기록" : "제1장 조사";
            Console.WriteLine($"{firstChapter} · {Goal}");
            Console.WriteLine($"제2장 조사 · {nextChapterGoal}\n");
            writeRescueJournal();
            if ((int)Progress.Stage >= (int)CampaignStage.LedgerRead)
                Console.WriteLine($"[{job}의 단서] {text.Origins[job]}\n");
            foreach (var entry in text.Lore.Where(entry => entry.MinStage <= (int)Progress.Stage))
                Console.WriteLine($"[{entry.Title}] {entry.Body}\n");
            cardSite = "journal";
            cardLines = [$"{firstChapter} · {Goal}", ..text.Lore.Where(entry => entry.MinStage <= (int)Progress.Stage).Select(entry => entry.Body)];
            if (Choose(currentGoal, Dialogue.Text("campaign.22"), Dialogue.Text("campaign.23")) == "0")
                return;
            FieldCaseConsole.Browse(Casebook, (int)Progress.Stage, checkpoint);
        }
    }
}
