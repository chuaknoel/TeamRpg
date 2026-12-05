using System.Text.Json.Serialization;

namespace TeamRpg;

public sealed record WorldCheckpoint(
    [property: JsonRequired] CampaignStage Stage,
    [property: JsonRequired] ReportTarget? Recipient,
    [property: JsonRequired] Dictionary<string, int> Cases,
    [property: JsonRequired] int ChapterTwoStep,
    [property: JsonRequired] string? ChapterTwoVerdict,
    [property: JsonRequired] bool FirstShopVisit = true,
    [property: JsonRequired] int SecretCodeCount = 0,
    int ChapterThreeStep = 0,
    string? GuideConsent = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SeasonState? Season = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string,string>? Requests = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<int,RoadVisit>? RoadMeetings { get; init; }

    internal int SchemaVersion => RoadMeetings != null ? 5 : Requests != null ? 4 : Season != null ? 3 : 2;
}

public sealed record RestoredGame(Player Player, List<Item> Items, CampaignProgress Campaign, WorldCheckpoint World);

internal sealed record PlayerSnapshot(
    [property: JsonRequired] string Name, [property: JsonRequired] string Job,
    [property: JsonRequired] int Level, [property: JsonRequired] int Experience,
    [property: JsonRequired] int Health, [property: JsonRequired] int Mana,
    [property: JsonRequired] int BaseAttack, [property: JsonRequired] int BaseDefense,
    [property: JsonRequired] int Gold);

internal sealed record SaveSnapshot(
    [property: JsonRequired] int Version, [property: JsonRequired] PlayerSnapshot Player,
    [property: JsonRequired] string[] Inventory, [property: JsonRequired] string? Weapon,
    [property: JsonRequired] string? Armor, [property: JsonRequired] string[] Purchased,
    [property: JsonRequired] WorldCheckpoint World)
{
    internal const int CurrentVersion = 5;

    internal static SaveSnapshot Capture(Player player, IReadOnlyList<Item> catalog, WorldCheckpoint world)
    {
        // 스키마 1의 아이템 키는 출시된 카탈로그의 고유 이름이다. 개명할 때는 버전을 올려 이전한다.
        var inventory = player.inventory.Select(item => item.Name).ToArray();
        var owned = inventory.ToHashSet(StringComparer.Ordinal);
        var bought = catalog.Where(item => item.isBuy || owned.Contains(item.Name))
            .Select(item => item.Name).Order(StringComparer.Ordinal).ToArray();
        var stats = new PlayerSnapshot(player.Name, player.Job, player.Level, player.Experience,
            player.Health, player.Mana, player.BaseAttack, player.BaseDefense, player.Gold);
        if (world.Cases == null)
            throw new InvalidDataException("사건 수첩이 없습니다.");
        var orderedCases = world.Cases.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
        return new SaveSnapshot(world.SchemaVersion, stats, inventory, player.equippedWeapon?.Name,
            player.equippedArmor?.Name, bought, world with { Cases = orderedCases });
    }

    internal RestoredGame Restore()
    {
        if (Version is < 2 or > CurrentVersion)
            throw new InvalidDataException($"지원하지 않는 저장 버전입니다 (v{Version}).");
        if (Player == null || World?.Cases == null || Purchased == null || Inventory == null)
            throw new InvalidDataException("저장에 필수 항목이 누락되었습니다.");
        var campaign = CampaignProgress.FromSave(World.Stage, World.Recipient);
        if (World.ChapterTwoStep is < 0 or > 4 || World.SecretCodeCount is < 0 or > 5 ||
            (World.Stage != CampaignStage.Completed && World.ChapterTwoStep != 0) ||
            (World.ChapterTwoStep < 3 ? World.ChapterTwoVerdict != null :
                World.ChapterTwoVerdict is not ("public" or "sealed")))
            throw new InvalidDataException("세계 진행과 선택의 순서가 올바르지 않습니다.");
        new FieldCasebook().Restore(World.Cases, World.Stage);
        new ChapterThreeProgress().Restore(World.ChapterThreeStep, World.GuideConsent,
            World.ChapterTwoStep, World.ChapterTwoVerdict, World.Recipient);
        SeasonJourney.Validate(World.Season, World.ChapterThreeStep, World.GuideConsent);
        RoadJournal.Validate(World.RoadMeetings, World.ChapterThreeStep, World.Season?.Chapter ?? 4);
        if (World.Requests != null)
            RequestJournal.ValidateWorld(World.Requests, JourneyReview.CompletedAt(World.Stage, World.ChapterTwoStep,
                World.ChapterThreeStep, World.Season), World.Season?.Facts, World.RoadMeetings, World.Season?.Chapter ?? 4);

        // 복원에 실패해도 현재 세션 및 싱글턴 카탈로그의 구매 플래그를 건드리지 않는다.
        var items = ItemManager.CreateCatalog();
        var byName = items.ToDictionary(item => item.Name, StringComparer.Ordinal);
        foreach (string name in Purchased)
        {
            if (name == null || !byName.TryGetValue(name, out var item) || item.isBuy)
                throw new InvalidDataException("알 수 없거나 중복된 상점 항목입니다.");
            item.isBuy = true;
        }

        var player = TeamRpg.Player.FromSave(Player);
        var equipment = new Dictionary<string, Item>(StringComparer.Ordinal);
        foreach (string name in Inventory)
        {
            if (name == null || !byName.TryGetValue(name, out var item) || !item.isBuy)
                throw new InvalidDataException("구매 기록과 인벤토리 항목이 일치하지 않습니다.");
            if (item.Type == JobOption.Potion)
                player.inventory.Add(item.PurchasedCopy());
            else if (equipment.TryAdd(name, item))
                player.inventory.Add(item);
            else
                throw new InvalidDataException("같은 장비가 여러 칸에 기록되어 있습니다.");
        }
        Item? HeldSlot(string? name) => name == null ? null :
            equipment.TryGetValue(name, out var held) ? held :
            throw new InvalidDataException("보유하지 않은 장비가 장착되어 있습니다.");

        player.RestoreSlots(HeldSlot(Weapon), HeldSlot(Armor));
        return new RestoredGame(player, items, campaign, World);
    }
}
