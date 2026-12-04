using System.Text.Json;

namespace TeamRpg;

internal sealed record CampaignScene(string Normal, string Army);
internal sealed record LoreEntry(string Title, string Body, int MinStage);
internal sealed record CampaignText(string Title, Dictionary<string, CampaignScene> Scenes,
    Dictionary<string, string> Origins, LoreEntry[] Lore)
{
    public static CampaignText Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "campaign.ko.json");
        using var stream = File.OpenRead(path);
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
        CampaignStage.Available => "상점의 4번 연락 창구에서 전단지나 작전 정보를 확인하라.",
        CampaignStage.Accepted => "여관 3번에서 귀환 장부를 확인하라.",
        CampaignStage.LedgerRead => "쉬운 던전에서 승리한 뒤 갈고리 표식 주변을 조사하라.",
        CampaignStage.TagFound => "상점 4번에서 관측패를 왕실 또는 가족에게 먼저 보여 주어라.",
        CampaignStage.Completed => $"제1장 완료 · 보고처 {RecipientName} · 서고 열람증 {Progress.PermitCount}개",
        _ => throw new InvalidOperationException("알 수 없는 조사 단계입니다.")
    };

    private string RecipientName => Progress.Recipient == ReportTarget.Crown ? "왕실" : "가족";

    private void ShowScene(string key)
    {
        var scene = text.Scenes[key];
        Console.WriteLine(job == "육군 이등별" ? scene.Army : scene.Normal);
    }

    private static string Choose(params string[] options)
    {
        while (true)
        {
            foreach (string option in options)
                Console.WriteLine(option);
            Console.Write("선택: ");
            string answer = Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
            if (options.Any(option => option.StartsWith(answer + ". ", StringComparison.Ordinal)))
                return answer;
            Console.WriteLine("표시된 번호를 입력하세요.");
        }
    }

    private static void Continue()
    {
        Console.WriteLine("\nEnter를 누르면 돌아갑니다.");
        if (Console.ReadLine() is null)
            throw new EndOfStreamException();
    }

    public void VisitContact()
    {
        Console.Clear();
        Console.WriteLine(text.Title);
        switch (Progress.Stage)
        {
            case CampaignStage.Available:
                ShowScene("notice");
                if (Choose("1. 마지막 점호 수락", "0. 지금은 떠난다") == "1")
                {
                    Progress.Accept();
                    checkpoint();
                    Console.WriteLine("의뢰를 수락했습니다.");
                }
                break;
            case CampaignStage.TagFound:
                var choice = Choose("1. 왕실에 송부", "2. 가족에게 먼저 보여 주기", "0. 돌아가기");
                if (choice != "0")
                {
                    var target = choice == "1" ? ReportTarget.Crown : ReportTarget.Family;
                    ShowScene(target == ReportTarget.Crown ? "crown" : "family");
                    if (Choose("1. 이 보고처로 확정", "0. 취소") == "1" && Progress.Report(target))
                    {
                        checkpoint();
                        ShowScene(target == ReportTarget.Crown ? "epilogueCrown" : "epilogueFamily");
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
        Console.Clear();
        Console.WriteLine("여관의 귀환 장부");
        if (Progress.Stage != CampaignStage.Available)
        {
            ShowScene("ledger");
            if (Progress.ReadLedger())
                checkpoint();
            Console.WriteLine(text.Origins[job]);
        }
        else
            Console.WriteLine("여관 주인이 닫힌 장부를 손으로 덮는다. 먼저 상점의 연락 창구에서 의뢰를 받아야 한다.");
        Console.WriteLine(Goal);
        Continue();
    }

    public void OnEasyVictory()
    {
        if (Progress.Stage != CampaignStage.LedgerRead)
            return;
        Console.WriteLine("\n젖은 바위 위에 장부와 같은 갈고리 표식이 보인다.");
        if (Choose("1. 현장을 조사해 관측패를 건진다", "0. 조사를 넘기고 귀환한다") == "1"
            && Progress.InspectSite(true))
        {
            checkpoint();
            ShowScene("site");
            Console.WriteLine("관측패 13호를 확보했습니다.");
        }
        Console.WriteLine(Goal);
        Continue();
    }

    public void OpenJournal(string nextChapterGoal, Action writeRescueJournal)
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine($"야전수첩 · {text.Title}");
            Console.WriteLine($"현재 목표 · {Goal}\n");
            Console.WriteLine($"제2장 조사 · {nextChapterGoal}\n");
            writeRescueJournal();
            if ((int)Progress.Stage >= (int)CampaignStage.LedgerRead)
                Console.WriteLine($"[{job}의 단서] {text.Origins[job]}\n");
            foreach (var entry in text.Lore.Where(entry => entry.MinStage <= (int)Progress.Stage))
                Console.WriteLine($"[{entry.Title}] {entry.Body}\n");
            if (Choose("1. 사건철 열기", "0. 정착지로 돌아가기") == "0")
                return;
            FieldCaseConsole.Browse(Casebook, (int)Progress.Stage, checkpoint);
        }
    }
}
