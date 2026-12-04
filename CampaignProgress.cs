namespace TeamRpg;

public enum CampaignStage { Available, Accepted, LedgerRead, TagFound, Completed }

public enum ReportTarget { Crown, Family }

public sealed class CampaignProgress
{
    public CampaignStage Stage { get; private set; } = CampaignStage.Available;
    public ReportTarget? Recipient { get; private set; }
    public int PermitCount => Stage == CampaignStage.Completed ? 1 : 0;

    internal static CampaignProgress FromSave(CampaignStage stage, ReportTarget? recipient)
    {
        if (!Enum.IsDefined(stage) || (stage == CampaignStage.Completed) != recipient.HasValue ||
            (recipient.HasValue && !Enum.IsDefined(recipient.Value)))
            throw new InvalidDataException("제1장의 조사 단계와 보고처가 일치하지 않습니다.");
        return new CampaignProgress { Stage = stage, Recipient = recipient };
    }

    public bool Accept() => Advance(CampaignStage.Available, CampaignStage.Accepted);

    public bool ReadLedger() => Advance(CampaignStage.Accepted, CampaignStage.LedgerRead);

    public bool InspectSite(bool easyVictory) =>
        easyVictory && Advance(CampaignStage.LedgerRead, CampaignStage.TagFound);

    public bool Report(ReportTarget target)
    {
        if (Stage != CampaignStage.TagFound || target is not (ReportTarget.Crown or ReportTarget.Family))
            return false;

        Recipient = target;
        Stage = CampaignStage.Completed;
        return true;
    }

    private bool Advance(CampaignStage required, CampaignStage next)
    {
        if (Stage != required)
            return false;

        Stage = next;
        return true;
    }
}
