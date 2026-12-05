namespace TeamRpg;

internal static class CatalogChecks
{
    internal static void Validate()
    {
        Dialogue.Text("arrival.brief");
        // These IDs are referenced by game code; extra writer-authored lines and pages are allowed.
        var groups = new (string Name, int Count)[] {
            ("game.displayMainMenu", 3), ("game.rest", 46), ("game.trueEnding", 15),
            ("shop.shopMenu", 16), ("shop.weaponShop", 8), ("shop.weaponBuy", 14), ("shop.weaponSell", 8),
            ("shop.armorShop", 9), ("shop.armorBuy", 12), ("shop.armorSell", 8),
            ("shop.haberDasheryShop", 9), ("shop.haberdasheryBuy", 3), ("shop.haberdasherySell", 7),
            ("shop.counter", 12), ("army.supplies", 2),
            ("campaign", 23), ("chapter2", 21), ("chapter3", 15), ("casebook", 12)
        };
        foreach (var group in groups)
            for (int i = 1; i <= group.Count; i++) Dialogue.Text($"{group.Name}.{i:00}");
        for (int i = 1; i <= 8; i++) Dialogue.Text($"shop.idle.{i}");
        _ = new FieldCasebook().Cases;
        var one = CampaignText.Load();
        foreach (var id in new[] { "notice", "ledger", "site", "crown", "family", "epilogueCrown", "epilogueFamily" })
            if (!one.Scenes.TryGetValue(id, out var scene) || string.IsNullOrWhiteSpace(scene?.Normal) ||
                string.IsNullOrWhiteSpace(scene.Army)) throw Missing("campaign", id);
        foreach (var job in new[] { "검투사", "수렵꾼", "암살자", "육군 이등별" })
            if (!one.Origins.TryGetValue(job, out var line) || string.IsNullOrWhiteSpace(line)) throw Missing("campaign", job);
        var two = ChapterTwoText.Load();
        CheckScenes("chapter2", two.Scenes, "entryCrown", "entryFamily", "testimony", "publicOutcome",
            "sealedOutcome", "correction", "afterPublic", "afterSealed");
        CheckPuzzle("chapter2", "archive", two.Archive);
        CheckPuzzle("chapter2", "canal", two.Canal);
        var three = ChapterThreeText.Load();
        CheckScenes("chapter3", three.Scenes, "entryPublic", "entrySealed", "rescueComplete", "consentIntro", "completion");
        foreach (string id in new[] { "sidepath", "sluice", "signal", "rescue" })
            CheckPuzzle("chapter3", id, three.Puzzles.GetValueOrDefault(id));
        foreach (string id in new[] { "public", "family", "private" })
            if (!three.Consent.TryGetValue(id, out var branch) || branch == null ||
                new[] { branch.Question, branch.Answer, branch.Readback, branch.Confirmed }.Any(string.IsNullOrWhiteSpace))
                throw Missing("chapter3", id);
    }

    private static void CheckScenes(string file, Dictionary<string, string> scenes, params string[] ids)
    {
        foreach (var id in ids)
            if (!scenes.TryGetValue(id, out string? value) || string.IsNullOrWhiteSpace(value)) throw Missing(file, id);
    }

    private static void CheckPuzzle(string file, string id, EvidencePuzzle? puzzle)
    {
        if (puzzle?.Options == null || puzzle.Correct < 1 || puzzle.Correct > puzzle.Options.Length ||
            puzzle.Options.Any(string.IsNullOrWhiteSpace) ||
            new[] { puzzle.Clue, puzzle.Success, puzzle.Retry }.Any(string.IsNullOrWhiteSpace)) throw Missing(file, id);
    }

    private static InvalidDataException Missing(string file, string id) =>
        new($"{file}.ko.json에서 '{id}'의 대사와 선택지를 확인하세요.");
}
