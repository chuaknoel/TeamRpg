namespace TeamRpg;

public sealed class ChapterThreeProgress
{
    public int Step { get; private set; }
    public string? GuideConsent { get; private set; }

    private string? routeVerdict;
    private ReportTarget? firstReport;
    private string? spokenAnswer;

    public static string? RouteFor(int chapterTwoStep, string? chapterTwoVerdict) =>
        chapterTwoStep != 4 ? null : chapterTwoVerdict switch
        {
            "public" => "family",
            "sealed" => "sluice",
            _ => null
        };

    public bool EnterRoute(int chapterTwoStep, string? chapterTwoVerdict, string route)
    {
        string? expected = RouteFor(chapterTwoStep, chapterTwoVerdict);
        if (Step != 0 || expected == null || route != expected)
            return false;
        routeVerdict = chapterTwoVerdict;
        Step = 1;
        return true;
    }

    public bool ConfirmGuide() => Advance(1);
    public bool RescueGuide() => Advance(2);

    private bool Advance(int requiredStep)
    {
        if (Step != requiredStep) return false;
        Step++;
        return true;
    }

    public static string? ConsentFor(ReportTarget? firstReport, string? chapterTwoVerdict) =>
        (firstReport, chapterTwoVerdict) switch
        {
            (ReportTarget.Crown, "public") => "public",
            (ReportTarget.Family, "public" or "sealed") => "family",
            (ReportTarget.Crown, "sealed") => "private",
            _ => null
        };

    public string? AskGuide(ReportTarget? firstReport, string? chapterTwoVerdict)
    {
        if (Step != 3 || chapterTwoVerdict != routeVerdict ||
            (this.firstReport.HasValue && firstReport != this.firstReport))
            return null;
        spokenAnswer = ConsentFor(firstReport, chapterTwoVerdict);
        if (spokenAnswer != null)
            this.firstReport = firstReport;
        return spokenAnswer;
    }

    public void CancelQuestion() => spokenAnswer = null;

    public bool ConfirmConsent(string? readback)
    {
        if (Step != 3 || spokenAnswer == null || spokenAnswer != readback)
            return false;
        GuideConsent = spokenAnswer;
        spokenAnswer = null;
        Step = 4;
        return true;
    }

    public void Restore(int step, string? guideConsent, int chapterTwoStep,
        string? chapterTwoVerdict, ReportTarget? firstReport)
    {
        string? expected = ConsentFor(firstReport, chapterTwoVerdict);
        if (step is < 0 or > 4 ||
            (step > 0 && (RouteFor(chapterTwoStep, chapterTwoVerdict) == null || expected == null)) ||
            (step < 4 ? guideConsent != null : guideConsent != expected))
            throw new InvalidDataException("제3장의 구조 단계와 길잡이가 확인한 공개 범위가 일치하지 않습니다.");

        Step = step;
        GuideConsent = guideConsent;
        routeVerdict = step == 0 ? null : chapterTwoVerdict;
        this.firstReport = firstReport;
        spokenAnswer = null;
    }
}
