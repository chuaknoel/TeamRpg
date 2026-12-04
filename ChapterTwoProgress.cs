namespace TeamRpg;

public sealed class ChapterTwoProgress
{
    public int Step { get; private set; }
    public string? Verdict { get; private set; }

    internal static string StationFor(ReportTarget firstReport, int step)
    {
        if (firstReport == ReportTarget.Crown)
            return step == 0 ? "archive" : "canal";
        return step == 0 ? "canal" : "archive";
    }

    public bool CollectEvidence(ReportTarget firstReport, string station)
    {
        if (Step >= 2 || firstReport is not (ReportTarget.Crown or ReportTarget.Family)
            || station != StationFor(firstReport, Step))
            return false;
        Step++;
        return true;
    }

    public bool Decide(string verdict)
    {
        if (Step != 2 || verdict is not ("public" or "sealed"))
            return false;
        Verdict = verdict;
        Step = 3;
        return true;
    }

    public bool CorrectNotice()
    {
        if (Step != 3) return false;
        Step = 4;
        return true;
    }

    public void Restore(int step, string? verdict)
    {
        if (step is < 0 or > 4 || (step < 3 ? verdict != null : verdict is not ("public" or "sealed")))
            throw new InvalidDataException("2장의 조사 단계와 증언 처리가 일치하지 않습니다.");
        Step = step;
        Verdict = verdict;
    }
}
