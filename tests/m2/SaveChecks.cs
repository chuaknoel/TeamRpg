using System.Text;
using TeamRpg;

internal static partial class M2Regression
{
    private static WorldCheckpoint NewWorld() =>
        new(CampaignStage.Available, null, new Dictionary<string, int>(), 0, null);

    private static void Save(SaveStore slot, Player hero, IReadOnlyList<Item> catalog, WorldCheckpoint world)
    {
        bool saved = slot.TrySave(hero, catalog, world, out var message);
        Expect(saved, message);
    }

    private static RestoredGame Load(SaveStore slot)
    {
        bool loaded = slot.TryLoad(out var result, out var message);
        Expect(loaded && result != null, message);
        return result!;
    }

    private static void SaveChecks(string root)
    {
        foreach (var job in new[] { "검투사", "육군 이등별" })
            Run($"저장 왕복 · {job} 성장·슬롯·상점·포션", () => RoundTrip(Path.Combine(root, job), job));
        Run("제1장 진행 다섯 단계·제2장 양 보고처 상태 복원", () => Milestones(Path.Combine(root, "states")));
        foreach (var job in new[] { "검투사", "육군 이등별" })
            Run($"정착지 메뉴 7 · {job} 최초 완료 보상과 재시작 후 재방문",
                () => CompletionReward(Path.Combine(root, "reward-" + job), job));
        Run("원본 손상 · 백업 로드와 손상 원본의 바이트 보존", () => Recovery(Path.Combine(root, "corrupt"), false));
        Run("미지원 버전 · 이전 백업과 원본 내용 보존", () => Recovery(Path.Combine(root, "future"), true));
        Run("단독 손상 파일에서 실패 후 새 저장 · 원본 보존", () => Unusable(Path.Combine(root, "unusable")));
        Run("장비·2장 데이터 불일치 · 정상/손상 백업의 독립 판정", () => FileIntegrity(Path.Combine(root, "integrity")));
        Run("잘못된 상태·사건·판결 거부 · 저장 교체 없음", () => InvalidWorlds(Path.Combine(root, "invalid")));
        Run("열린 파일 교체 실패 · 이전 상태와 재시도", () => BlockReplacement(Path.Combine(root, "busy")));
        Run("동시 쓰기·낡은 세션 충돌과 재로드 후 갱신", () => ParallelSaves(Path.Combine(root, "stale")));
    }

    private static void CompletionReward(string directory, string job)
    {
        var slot = new SaveStore(directory);
        var hero = new Player("마지막 정정", job);
        hero.EarnExperience(10);
        var world = new WorldCheckpoint(CampaignStage.Completed, ReportTarget.Crown, new(), 3, "public");
        Save(slot, hero, ItemManager.CreateCatalog(), world);
        string? oldFolder = Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
        var previousInput = Console.In;
        try
        {
            Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", directory);
            // 저장된 탐사로 실제 정착지 7번 명령을 시작한다. 두 번째 실행은 새 게임 객체로 복원한다.
            foreach (string inputs in new[] { "2\n0\n", "0\n" })
            {
                var game = (Game)Activator.CreateInstance(typeof(Game), nonPublic: true)!;
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var restored = Load(new SaveStore(directory));
                typeof(Game).GetMethod("InitializeGameObjects", flags)!.Invoke(game, new object[] { restored });
                using var reader = new StringReader(inputs);
                Console.SetIn(reader);
                typeof(Game).GetMethod("ProcessMainMenuChoice", flags)!.Invoke(game, new object[] { "7" });
                Console.SetIn(previousInput);
                var saved = Load(new SaveStore(directory));
                Expect(saved.World.ChapterTwoStep == 4 && saved.World.ChapterTwoVerdict == "public" &&
                    saved.Campaign.PermitCount == 1 && saved.Player.Experience == (job == "육군 이등별" ? 0 : 30) &&
                    saved.Player.Level == (job == "육군 이등별" ? 1 : 2), "신규 완료/재방문 이후 저장된 경험치와 보상");
            }
        }
        finally { Console.SetIn(previousInput); Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", oldFolder); }
    }


    private static void RoundTrip(string directory, string job)
    {
        bool army = job == "육군 이등별";
        var slot = new SaveStore(directory);
        Expect(!slot.HasSave && !slot.TryLoad(out var empty, out _) && empty == null, "새 슬롯이 비어 있어야 함");
        var catalog = ItemManager.CreateCatalog();
        var hero = new Player("한글 이름", job);
        hero.EarnExperience(70);
        hero.Gold = army ? 1_000_000 : 4100;
        hero.Health -= 9;
        hero.Mana -= 4;
        var weapon = catalog.Single(x => x.Name == (army ? "K2소총" : "무딘 강철검"));
        var armor = catalog.Single(x => x.Name == "패디드 아머");
        hero.inventory.Add(weapon);
        hero.inventory.Add(armor);
        Expect(hero.EquipItem(weapon) && hero.EquipItem(armor), "정상 장착 불가");
        var potion = catalog.Single(x => x.Name == "엘릭서");
        var shop = new Shop(catalog, hero);
        Expect(shop.TryBuyPotion(potion) && shop.TryBuyPotion(potion), "포션 두 개 획득 실패");
        var cases = new Dictionary<string, int> { ["bell"] = 1, ["ledger"] = 0, ["tray"] = 1 };
        var target = army ? ReportTarget.Family : ReportTarget.Crown;
        var world = new WorldCheckpoint(CampaignStage.Completed, target, cases, 3, army ? "sealed" : "public", false, 5);
        Save(slot, hero, catalog, world);
        Expect(slot.HasSave, "첫 저장 누락");
        var copy = Load(new SaveStore(directory));
        Expect(copy.Player.Name == hero.Name && copy.Player.Job == job && copy.Player.Level == (army ? 1 : 3) &&
            copy.Player.Experience == (army ? 0 : 70) && copy.Player.MaxHealth == hero.MaxHealth &&
            copy.Player.Health == hero.Health && copy.Player.Mana == hero.Mana && copy.Player.Gold == hero.Gold &&
            copy.Player.attack == hero.attack && copy.Player.defense == hero.defense, "능력치·성장·골드 복원");
        var bag = copy.Player.inventory;
        Expect(bag.Select(i => i.Name).SequenceEqual(hero.inventory.Select(i => i.Name)) &&
            ReferenceEquals(copy.Player.equippedWeapon, bag[0]) && ReferenceEquals(copy.Player.equippedArmor, bag[1]) &&
            !ReferenceEquals(bag[2], bag[3]) && copy.Player.GetPotionCount("HP") == 2, "장비·소모품 수량과 참조");
        Expect(copy.Items.Where(i => i.isBuy).Select(i => i.Name).ToHashSet().SetEquals(new[] { weapon.Name, armor.Name, potion.Name }),
            "카탈로그 거래 내역 복원");
        Expect(copy.Campaign.Recipient == target && copy.Campaign.PermitCount == 1 && copy.World.ChapterTwoStep == 3 &&
            copy.World.ChapterTwoVerdict == world.ChapterTwoVerdict && !copy.World.FirstShopVisit && copy.World.SecretCodeCount == 5 &&
            cases.OrderBy(x => x.Key).SequenceEqual(copy.World.Cases.OrderBy(x => x.Key)), "세계 상태·판결·분기");
        var restoredShop = new Shop(copy.Items, copy.Player);
        Expect(!restoredShop.TrySellItem(bag[0]) && restoredShop.TrySellItem(bag[2]) && copy.Player.UsePotion("HP") &&
            copy.Player.GetPotionCount("HP") == 0, "복원 직후 실제 장착품·포션 거래");
    }

    private static void Milestones(string directory)
    {
        var slot = new SaveStore(directory);
        var hero = new Player("기록", "수렵꾼");
        var catalog = ItemManager.CreateCatalog();
        foreach (CampaignStage stage in Enum.GetValues<CampaignStage>())
        {
            if (stage == CampaignStage.Completed) continue;
            var world = NewWorld() with { Stage = stage };
            Save(slot, hero, catalog, world);
            var copy = Load(slot);
            Expect(copy.Campaign.Stage == stage && copy.Campaign.Recipient == null && copy.Campaign.PermitCount == 0,
                $"미완료 1장 단계 {stage} 복원");
        }
        foreach (var who in new[] { ReportTarget.Crown, ReportTarget.Family })
            for (int step = 0; step <= 4; step++)
            {
                string? value = step >= 3 ? (who == ReportTarget.Crown ? "public" : "sealed") : null;
                var world = new WorldCheckpoint(CampaignStage.Completed, who, new(), step, value);
                Save(slot, hero, catalog, world);
                var result = Load(new SaveStore(directory));
                var chapter = new ChapterTwoProgress();
                chapter.Restore(result.World.ChapterTwoStep, result.World.ChapterTwoVerdict);
                Expect(result.Campaign.Recipient == who && result.Campaign.PermitCount == 1 &&
                    chapter.Step == step && chapter.Verdict == value, $"2장 {who} 단계 {step} 복원");
            }
    }

    private static void Recovery(string directory, bool future)
    {
        var slot = new SaveStore(directory);
        var hero = new Player("복구", "검투사");
        var catalog = ItemManager.CreateCatalog();
        hero.Gold = 100;
        Save(slot, hero, catalog, NewWorld());
        hero.Gold = 200;
        Save(slot, hero, catalog, NewWorld());
        var backup = File.ReadAllBytes(slot.BackupPath);
        byte[] original = Encoding.UTF8.GetBytes(future ? "{\"version\":987}" : "{");
        File.WriteAllBytes(slot.FilePath, original);
        var restart = new SaveStore(directory);
        var copy = Load(restart);
        Expect(copy.Player.Gold == 100 && original.SequenceEqual(File.ReadAllBytes(restart.FilePath)) &&
            backup.SequenceEqual(File.ReadAllBytes(restart.BackupPath)), "백업 로드가 원본을 변경 또는 잘못된 세대 선택");
        copy.Player.Gold++;
        Save(restart, copy.Player, copy.Items, copy.World);
        Expect(Load(new SaveStore(directory)).Player.Gold == 101 && backup.SequenceEqual(File.ReadAllBytes(restart.BackupPath)),
            "복구 뒤 새 주 저장 또는 이전 정상 백업 훼손");
        var preserved = Directory.GetFiles(directory, "save.preserved-*.json");
        Expect(preserved.Length == 1 && original.SequenceEqual(File.ReadAllBytes(preserved[0])), "원본 바이트 보존");
    }

    private static void Unusable(string directory)
    {
        Directory.CreateDirectory(directory);
        var broken = Encoding.UTF8.GetBytes("{\"version\":1}");
        File.WriteAllBytes(Path.Combine(directory, "save.json"), broken);
        var slot = new SaveStore(directory);
        Expect(!slot.TryLoad(out var copy, out string error) && copy == null && !string.IsNullOrWhiteSpace(error) &&
            broken.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "손상된 단독 주 저장 처리가 원본 변경");
        Save(slot, new Player("새 기록", "암살자"), ItemManager.CreateCatalog(), NewWorld());
        var path = Directory.GetFiles(directory, "save.preserved-*.json").Single();
        Expect(broken.SequenceEqual(File.ReadAllBytes(path)) && Load(slot).Player.Name == "새 기록", "미지원 상태에서 새 탐사 보존");
    }

    private static void FileIntegrity(string directory)
    {
        var store = new SaveStore(directory);
        var hero = new Player("원본", "검투사");
        var catalog = ItemManager.CreateCatalog();
        Save(store, hero, catalog, NewWorld());
        var valid = File.ReadAllBytes(store.FilePath);
        foreach (bool wrongWeapon in new[] { true, false })
        {
            var json = System.Text.Json.Nodes.JsonNode.Parse(valid)!.AsObject();
            if (wrongWeapon) json["weapon"] = "패디드 아머";
            else
            {
                var world = json["world"]!.AsObject();
                world["stage"] = 4;
                world["recipient"] = 0;
                world["chapterTwoStep"] = 2;
                world["chapterTwoVerdict"] = "public";
            }
            var primary = Encoding.UTF8.GetBytes(json.ToJsonString());
            File.WriteAllBytes(store.FilePath, primary);
            File.WriteAllBytes(store.BackupPath, valid);
            var fresh = new SaveStore(directory);
            Expect(Load(fresh).Player.Name == "원본" && File.ReadAllBytes(store.FilePath).SequenceEqual(primary),
                "불일치 스냅샷에서 정상 백업 복원");
            byte[] unavailable = Encoding.UTF8.GetBytes("{\"version\":321}");
            File.WriteAllBytes(store.BackupPath, unavailable);
            Expect(!fresh.TryLoad(out var partial, out _) && partial == null &&
                File.ReadAllBytes(store.FilePath).SequenceEqual(primary) &&
                File.ReadAllBytes(store.BackupPath).SequenceEqual(unavailable), "두 파일 불량 시 일부 복원·변경");
        }
    }

    private static void InvalidWorlds(string directory)
    {
        var slot = new SaveStore(directory);
        var hero = new Player("검증", "검투사");
        var catalog = ItemManager.CreateCatalog();
        var start = NewWorld();
        Save(slot, hero, catalog, start);
        byte[] intact = File.ReadAllBytes(slot.FilePath);
        var complete = start with { Stage = CampaignStage.Completed, Recipient = ReportTarget.Crown };
        foreach (var invalid in new[] { start with { Cases = new() { ["tray"] = 0 } },
            start with { Cases = new() { ["bell"] = 2 } }, start with { Cases = new() { ["unknown"] = 0 } },
            start with { ChapterTwoStep = 1 }, start with { Recipient = ReportTarget.Family },
            complete with { Recipient = null }, complete with { ChapterTwoStep = 2, ChapterTwoVerdict = "public" },
            complete with { ChapterTwoStep = 4, ChapterTwoVerdict = "unknown" }, start with { SecretCodeCount = 6 } })
        {
            Expect(!slot.TrySave(hero, catalog, invalid, out _) && intact.SequenceEqual(File.ReadAllBytes(slot.FilePath)) &&
                !File.Exists(slot.BackupPath), "유효하지 않은 입력이 저장 또는 백업을 교체함");
        }
    }

    private static void BlockReplacement(string directory)
    {
        var slot = new SaveStore(directory);
        var hero = new Player("파일 잠금", "검투사");
        var catalog = ItemManager.CreateCatalog();
        Save(slot, hero, catalog, NewWorld());
        var previous = File.ReadAllBytes(slot.FilePath);
        hero.Gold = 33;
        // Windows 상에서 읽기는 허용하고 원자 교체에 필요한 삭제 공유만 거부한다.
        using (File.Open(slot.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            Expect(!slot.TrySave(hero, catalog, NewWorld(), out _), "열린 파일을 교체함");
        Expect(previous.SequenceEqual(File.ReadAllBytes(slot.FilePath)) &&
            !Directory.EnumerateFiles(directory, ".pending-*").Any(), "실패 이후 원본 또는 임시 파일 상태");
        Save(slot, hero, catalog, NewWorld());
        var backup = File.ReadAllBytes(slot.BackupPath);
        Save(slot, hero, catalog, NewWorld());
        Expect(previous.SequenceEqual(backup) && backup.SequenceEqual(File.ReadAllBytes(slot.BackupPath)) &&
            Load(slot).Player.Gold == 33, "재시도 또는 동일 내용 재저장으로 백업 훼손");
    }

    private static void ParallelSaves(string directory)
    {
        var hero = new Player("동시 탐사", "검투사");
        var catalog = ItemManager.CreateCatalog();
        Save(new SaveStore(directory), hero, catalog, NewWorld());
        var a = new SaveStore(directory);
        var b = new SaveStore(directory);
        var left = Load(a);
        var right = Load(b);
        left.Player.Gold = 31;
        right.Player.Gold = 45;
        using var start = new ManualResetEventSlim();
        var tasks = new[] { Task.Run(() => { start.Wait(); return a.TrySave(left.Player, left.Items, left.World, out _); }),
            Task.Run(() => { start.Wait(); return b.TrySave(right.Player, right.Items, right.World, out _); }) };
        start.Set();
        Task.WaitAll(tasks);
        Expect(tasks.Count(t => t.Result) == 1, "동시 저장 성공 수");
        var stale = tasks[0].Result ? b : a;
        int winner = tasks[0].Result ? 31 : 45;
        Expect(!stale.TrySave(hero, catalog, NewWorld(), out _) && Load(new SaveStore(directory)).Player.Gold == winner,
            "늦은 저장이 승자의 상태를 덮어씀");
        var latest = Load(stale);
        latest.Player.Gold++;
        Save(stale, latest.Player, latest.Items, latest.World);
        Expect(Load(new SaveStore(directory)).Player.Gold == winner + 1, "다시 읽은 최신 세션 저장 실패");
    }
}
