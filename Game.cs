using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using NAudio.Wave;

namespace TeamRpg
{
    // Game 클래스 - 게임 전체를 관리하고 통제하는 클래스입니다.
    public class Game
    {
        
        // 싱글톤 패턴 구현
        private static Game instance = null;

        // 외부에서 Game 인스턴스에 접근할 수 있는 정적 속성
        public static Game Instance
        {
            get
            {
                if (instance == null)
                    instance = new Game();

                return instance;
            }
        }

        // 게임에 필요한 주요 객체들
        public Player player;        // 플레이어 객체
        public Monster monster;      // 몬스터 객체
        public Battle battle;        // 전투 관리 객체
        public Shop shop;            // 상점 객체
        public List<Item> items;     // 게임 내 존재하는 모든 아이템 목록

        internal CampaignConsole Chapter { get; private set; } = null!;
        private SaveStore saveStore = new();
        private DispatchRegistry registry = null!;
        private EncounterCatalog encounters = null!;
        private readonly ChapterTwoProgress chapterTwo = new();
        private readonly ChapterThreeProgress chapterThree = new();
        private SeasonJourney season = new();
        private RequestJournal requests = new();
        private RoadJournal road = new();
        private string? saveWarning;
        private string? returnNotice;
        private Action? nextField;
        private (Action Open, string? Dungeon)? retryField;

        private Random random;       // 랜덤 요소를 위한 난수 생성기

        // 게임 실행 상태
        private bool isRunning;      // 게임이 현재 실행 중인지 여부

        // 생성자
        private Game()
        {
            // 게임에 필요한 객체들을 초기화
            InitializeGame();
        }

        // 게임 초기화 메서드
        private void InitializeGame()
        {
            // 랜덤 객체 초기화
            random = new Random();

            // 아이템 목록 초기화
            items = ItemManager.Instance.Items;

            // 게임 상태 초기화
            isRunning = false;

            Console.WriteLine("게임 시스템이 초기화되었습니다.");
        }

        // 게임 시작 메서드
        public void Start()
        {
            // 이미 게임이 실행 중이면 중복 실행 방지
            if (isRunning)
            {
                Console.WriteLine("게임이 이미 실행 중입니다.");
                return;
            }

            // 게임 실행 상태로 변경
            isRunning = true;

            // 게임 시작 화면 표시
            encounters = EncounterCatalog.Load(GameContentPath.For("monsters.json"));
            foreach (var book in SeasonCatalog.Load().Values)
            foreach (var node in book.Nodes.Values)
            foreach (var choice in node.Choices)
                if (choice.Battle is string id && !encounters.HasEncounter(id))
                    throw new InvalidDataException($"{book.Number}장 {node.Title} · 정의되지 않은 조우 '{id}'");
            registry = new DispatchRegistry(saveStore);
            DisplayStartScreen();

            if (!StartSession())
                return;

            // 메인 게임 루프 실행
            GameLoop();

            // 게임 종료 시 실행될 코드
            Console.WriteLine("게임이 종료되었습니다. 다음에 또 뵙겠습니다!");
        }

        // 키보드 버퍼를 비우는 메서드
        private void ClearKeyboardBuffer()
        {
            while (Console.KeyAvailable)
            {
                Console.ReadKey(true); // true는 키 입력을 화면에 표시하지 않음
            }
        }

        // 시작 화면 표시 메서드
        private void DisplayStartScreen()
        {
            Screen.Clear();
            Screen.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("========================================");
            Console.WriteLine("          Into the Abyss            ");
            Console.WriteLine("========================================");
            Screen.ResetColor();
            Console.WriteLine("\n정체를 알 수 없는 심연의 던전에 오신 것을 환영합니다!");
            Console.WriteLine("던전을 탐험하고, 미스테리한 사건에 직면하며 엔딩에 도달해보세요.");

        }

        // 플레이어 생성 메서드
        // 플레이어 생성 메서드
        // CreatePlayer 메서드의 관련 부분을 수정합니다 - Game.cs 파일 내부
        private void CreatePlayer(bool signedDispatch = false)
        {
            Screen.Clear();
            Console.WriteLine("캐릭터 생성을 시작합니다.");

            // 이름 입력 받기
            Console.Write("당신의 이름을 입력하세요: ");
            string name = Console.ReadLine();

            // 이름이 비어있으면 기본 이름 설정
            if (string.IsNullOrWhiteSpace(name))
            {
                name = "용사";
                Console.WriteLine("이름이 입력되지 않아 '용사'로 설정되었습니다.");
            }

            string? job = signedDispatch ? "육군 이등별" : null;
            while (job == null)
            {
                Console.WriteLine("직업을 선택하세요.");
                Console.WriteLine("1. 검투사 · 체력과 방어   2. 수렵꾼 · 균형과 추적   3. 암살자 · 강한 일격");
                Console.WriteLine("4. 등록소 주변 살피기");
                Console.Write("선택: ");
                switch (Screen.ReadChoice())
                {
                    case "1": job = "검투사"; break;
                    case "2": job = "수렵꾼"; break;
                    case "3": job = "암살자"; break;
                    case "4":
                        if (!registry.Inspect()) break;
                        if (registry.DispatchSlot.HasSave)
                        {
                            Console.WriteLine("이미 파견 기록이 있습니다. 타이틀에서 파견 기록을 이어갈 수 있습니다.");
                            break;
                        }
                        if (registry.Sign())
                        {
                            job = "육군 이등별";
                            saveStore = registry.DispatchSlot;
                        }
                        break;
                    case null: throw new EndOfStreamException();
                    default: Console.WriteLine("표시된 번호를 입력하세요."); break;
                }
            }

            // 화면 지우기
            Screen.Clear();

            // 플레이어 객체 생성
            player = new Player(name, job);

            // 기본 장비 지급
            GiveStartingItems();

            Console.WriteLine("\n캐릭터 생성이 완료되었습니다! 게임을 시작합니다.");

            // 스토리 스킵 옵션 추가
            Screen.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n'G'키를 누르면 일반 직업의 과거 이야기를 건너뜁니다. 칙서는 이어서 진행됩니다.");
            Console.WriteLine("Q. 칙서 요약을 들고 정착지로 바로 가기");
            Screen.ResetColor();
            Console.WriteLine("Enter. 직업 이야기부터 읽기   Space. 읽는 중인 단락 바로 펼치기");

            // 키 입력 확인
            ConsoleKeyInfo keyInfo = Console.ReadKey(true);
            if (keyInfo.Key == ConsoleKey.Q || keyInfo.KeyChar == 'ㅂ')
            {
                quickArrival = true;
                return;
            }

            // 입력된 키의 문자를 확인 - 영문 'G', 'g' 또는 한글 'ㅎ' 확인
            bool skipStory = (keyInfo.Key == ConsoleKey.G || keyInfo.KeyChar == 'g' || keyInfo.KeyChar == 'G' || keyInfo.KeyChar == 'ㅎ') && (job != "육군 이등별");

            // 직업별 스토리 표시 (육군 이등별은 스킵)
            if (job != "육군 이등별" && !skipStory)
            {
                ShowJobStory(job);
            }

            // 모든 직업에 대해 왕의 칙서 표시
            ShowRoyalDecree();

            // 키 입력 후 화면 다시 지우기
            Screen.Clear();
        }

        private void ShowJobStory(string job)
        {
            Music.PlayMusic(Path.Combine(AppContext.BaseDirectory, "Audio", "jobstory.wav"));
            Dialogue.Play(job switch
            {
                "검투사" => "origin.gladiator",
                "수렵꾼" => "origin.hunter",
                "암살자" => "origin.assassin",
                _ => throw new InvalidOperationException("일반 직업 서막이 없습니다.")
            });
        }

        private void ShowRoyalDecree()
        {
            Console.WriteLine("Space로 현재 단락을 바로 펼칠 수 있습니다.");
            Dialogue.Play(player.Job == "육군 이등별" ? "decree.army" : "decree.crown");
            Music.StopMusic();
        }

        // 시작 장비 지급 메서드
        // 시작 장비 지급 메서드 수정
        private void GiveStartingItems()
        {
            // 플레이어 직업에 따른 기본 무기 찾기
            Item startingWeapon = null;
            Item startingArmor = null;

            // 모든 아이템을 검사하며 직업에 맞는 기본 장비 찾기
            foreach (Item item in items)
            {
                // 기본 방어구는 "패디드 아머" (방어구, 가장 낮은 방어력)
                if (item.Job == "방어구" && item.Name == "패디드 아머" && item.Gold == 0)
                {
                    startingArmor = item;
                    item.isBuy = true; // 구매한 것으로 표시
                }

                // 육군 이등별인 경우 K2소총 지급 (Gold 값에 상관없이)
                if (player.Job == "육군 이등별" && item.Job == "육군 이등별" && item.Name == "K2소총")
                {
                    startingWeapon = item;
                    item.isBuy = true; // 구매한 것으로 표시
                }
                // 일반 직업의 경우 기존 논리대로 Gold가 0인 직업별 무기 지급
                else if (player.Job != "육군 이등별" && item.Job == player.Job && item.Gold == 0 && item.Attack > 0)
                {
                    startingWeapon = item;
                    item.isBuy = true; // 구매한 것으로 표시
                }
            }

            // 기본 장비 인벤토리에 추가 (자동 장착 없음)
            if (startingWeapon != null)
            {
                player.inventory.Add(startingWeapon);
                Console.WriteLine($"기본 무기를 지급받았습니다: {startingWeapon.Name}");

                // 육군 이등별인 경우 추가 메시지
                if (player.Job == "육군 이등별" && startingWeapon.Name == "K2소총")
                {
                    Screen.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("army.supplies.01", 0);
                    Screen.ResetColor();
                }
            }
            if (startingArmor != null)
            {
                player.inventory.Add(startingArmor);
                Console.WriteLine($"기본 방어구를 지급받았습니다: {startingArmor.Name}");
            }

            // 시작 골드 - 육군 이등별은 특별 지급
            if (player.Job == "육군 이등별")
            {
                player.Gold = 1000000; // 100만 골드 지급
                Screen.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("육군 이등별 특별 지원금 1,000,000G가 지급되었습니다!");
                Dialogue.Say("army.supplies.02", 0);
                Screen.ResetColor();
            }
            else
            {
                player.Gold = 0;
            }
            Console.WriteLine($"던전을 탐험하며, 선발대의 흔적을 찾고 더 많은 골드와 아이템을 모아보세요!");
            Console.WriteLine("\n인벤토리에서 장비를 장착하여 던전에 도전해보세요!");
        }

        // 게임 객체 초기화 메서드
        private void InitializeGameObjects(RestoredGame? restored = null)
        {
            season = new SeasonJourney(restored?.World.Season);
            road = new RoadJournal(restored?.World.RoadMeetings);
            requests = new RequestJournal(restored?.World.Requests) { Road = road, CurrentChapter = () => season.State?.Chapter ?? 4 };
            var progress = restored?.Campaign ?? new CampaignProgress();
            var book = new FieldCasebook();
            if (restored != null)
            {
                player = restored.Player;
                items = restored.Items;
                book.Restore(restored.World.Cases, progress.Stage);
                chapterTwo.Restore(restored.World.ChapterTwoStep, restored.World.ChapterTwoVerdict);
                chapterThree.Restore(restored.World.ChapterThreeStep, restored.World.GuideConsent,
                    chapterTwo.Step, chapterTwo.Verdict, progress.Recipient);
                secretCodeCount = restored.World.SecretCodeCount;
                isFirstTimeInMainMenu = false;
            }
            Chapter = new CampaignConsole(CampaignText.Load(), player.Job, progress, book, Checkpoint);
            shop = new Shop(items, player);
            if (restored != null)
                shop.FirstVisit = restored.World.FirstShopVisit;

            // 전투 시스템 객체 생성
            battle = new Battle();

            Console.WriteLine("게임 객체 초기화가 완료되었습니다.");
        }

        internal void OpenDispatchRegistry()
        {
            if (registry.HasPass) registry.ShowPass();
            else registry.Inspect();
            Console.WriteLine("등록소를 나와 정착지로 돌아갑니다.");
            WaitForKeyPress();
        }

        private bool StartSession()
        {
            SaveStore primary = saveStore;
            SaveStore dispatch = registry.DispatchSlot;
            bool signedDispatch = false;
            while (true)
            {
                if (primary.HasSave || dispatch.HasSave)
                    Console.WriteLine(primary.HasSave ? "원정대 기록 · 1. 이어하기   2. 새 게임   0. 종료" :
                        "파견대 기록 · 1. 이어하기   2. 새 게임   0. 종료");
                else Console.WriteLine("원정대 기록 · 2. 새 게임   0. 종료");
                if (dispatch.HasSave && primary.HasSave) Console.WriteLine("3. 별도 파견 기록 이어하기");
                if (!dispatch.HasSave && registry.HasPass) Console.WriteLine("3. 야간 파견장으로 별도 기록 시작");
                Console.WriteLine("13. 표시·소리 설정   현장 선택 중 S로 설정 열기");
                Console.Write("선택: ");
                string? choice = Screen.ReadChoice();
                if (choice == null || choice == "0") { isRunning = false; return false; }
                if (choice == "13") { PlaySettings.Open(); continue; }
                if (choice == "2")
                {
                    if (primary.HasSave)
                    {
                        Console.WriteLine("새 일반 원정이 정착지에 도착하면 기본 슬롯을 교체합니다. 1. 새로 시작   0. 돌아가기");
                        if (Screen.ReadChoice() != "1") continue;
                    }
                    break;
                }
                if (choice == "3" && registry.HasPass && !dispatch.HasSave)
                {
                    if (!registry.Sign()) continue;
                    signedDispatch = true;
                    saveStore = dispatch;
                    break;
                }
                SaveStore? selected = choice switch
                {
                    "1" when primary.HasSave => primary,
                    "1" when dispatch.HasSave => dispatch,
                    "3" when primary.HasSave && dispatch.HasSave => dispatch,
                    _ => null
                };
                if (selected == null) { Console.WriteLine("표시된 번호를 입력하세요."); continue; }
                if (selected.TryLoad(out var restored, out string message) && restored != null)
                {
                    saveStore = selected;
                    InitializeGameObjects(restored);
                    Console.WriteLine(message);
                    Console.WriteLine($"{player.Name} · {player.Job} Lv.{player.Level}의 기록에서 이어갑니다.");
                    nextField = MainEnding.For(season.State) == null ? OpenCurrentField : null;
                    return true;
                }
                Console.WriteLine(message);
            }
            CreatePlayer(signedDispatch);
            InitializeGameObjects();
            Checkpoint();
            return true;
        }

        private WorldCheckpoint CurrentWorld() =>
            new WorldCheckpoint(Chapter.Progress.Stage, Chapter.Progress.Recipient,
                Chapter.Casebook.Export(), chapterTwo.Step, chapterTwo.Verdict, shop.FirstVisit, secretCodeCount,
                chapterThree.Step, chapterThree.GuideConsent, season.State, requests.Snapshot) { RoadMeetings = road.Snapshot };

        private bool SaveSession(out string message)
        {
            bool ok = saveStore.TrySave(player, items, CurrentWorld(), out message);
            saveWarning = ok ? null : message;
            return ok;
        }

        private void Checkpoint() => SaveSession(out _);

        private void OpenExpedition()
        {
            retryField = (OpenExpedition, null);
            SaveSnapshot? beforeBattle = null;
            bool Fight(string encounter)
            {
                beforeBattle = SaveSnapshot.Capture(player, items, CurrentWorld());
                if (FightEncounter(encounter)) return true;
                // 패배는 안전 지점 재도전 화면에서 처리한다.
                beforeBattle = null;
                return false;
            }
            bool SaveResult()
            {
                if (!SaveSession(out string message))
                {
                    Console.WriteLine(message);
                    return false;
                }
                beforeBattle = null;
                return true;
            }
            try
            {
                SeasonConsole.OpenWithResidents(season, chapterThree, Chapter.Progress.Recipient, chapterTwo.Verdict,
                    SaveResult, Fight, (id, line) => Dialogue.Show(id, line), VisitResidents, VisitRequestBoard,
                    road.Hint, chapter => road.Open(chapter, player, SaveResult),
                    (chapter, completed) => RoadRequests.Notice(road, requests, chapter, completed));
            }
            finally
            {
                if (beforeBattle != null)
                {
                    InitializeGameObjects(beforeBattle.Restore());
                    returnNotice = "전투 결과를 저장하지 못해 전투 전 물품과 능력치로 돌아왔습니다.";
                }
            }
        }

        private void VisitResidents(int completed, IReadOnlyDictionary<string,string> facts, string? name = null)
        {
            TownVoices.Conversations(completed, facts, requests, () => SaveSession(out _), name?.Trim(), road);
        }

        private void VisitRequestBoard(int completed, IReadOnlyDictionary<string,string> facts) =>
            ResidentRequests.OpenBoard(completed, facts, requests, () => SaveSession(out _));

        private string CurrentGoal() => Chapter.Progress.Stage switch
        {
            CampaignStage.Available => "상점 연락 창구에서 ‘마지막 점호’ 의뢰 받기",
            CampaignStage.Accepted => "여관 · 귀환 장부 확인",
            CampaignStage.LedgerRead => "쉬운 던전 · 갈고리 표식 조사",
            CampaignStage.TagFound => "상점 연락 창구 · 관측패를 누구에게 맡길지 정하기",
            _ when chapterTwo.Step < 4 => NextChapterGoal(),
            _ when chapterThree.Step < 4 => chapterThree.Step switch
            {
                0 => chapterTwo.Verdict == "public" ? "옆길 · 나루의 매듭 찾기" : "수문 · 관리인의 신호 확인",
                1 => "수로 · 반대편의 새 응답 확인",
                2 => "수로 · 안쪽 사람들과 빗장 열기",
                _ => "귀환길 · 길잡이에게 공개할 범위 묻기"
            },
            _ when season.NextBook is {} next => $"제{next.Number}장 · {next.Title}의 첫 현장으로",
            _ => SeasonConsole.Goal(season, chapterThree.Step)
        };

        private void OpenCurrentField()
        {
            string last = season.State != null ? SeasonConsole.CheckpointSummary(season)
                : chapterThree.Step == 4 ? "길잡이에게 물어 전달할 범위를 확인했다."
                : chapterThree.Step == 3 ? "수문에서 길잡이와 일행 일곱을 데리고 나왔다."
                : chapterThree.Step == 2 ? "수로 반대편에서 길잡이가 보낸 응답을 확인했다."
                : chapterThree.Step == 1 ? "닫힌 수로의 첫 통로를 건넜다."
                : chapterTwo.Step == 4 ? "정착지 공고가 정정되어 수색이 다시 열렸다."
                : chapterTwo.Step == 3 ? "관리인의 증언을 어떻게 남길지 결정했다."
                : chapterTwo.Step == 2 ? "서고와 수로에서 두 증거를 확보했다."
                : chapterTwo.Step == 1 ? (Chapter.Progress.Recipient == ReportTarget.Crown ? "서고에서 첫 증거를 확보했다." : "수로에서 첫 증거를 확보했다.")
                : Chapter.Progress.Stage == CampaignStage.Completed ? "첫 보고를 마치고 열람증을 받았다."
                : Chapter.Progress.Stage switch
                {
                    CampaignStage.TagFound => "물가의 갈고리 표식에서 13호 관측패를 회수했다.",
                    CampaignStage.LedgerRead => "여관에서 마지막 귀환 장부를 대조했다.",
                    CampaignStage.Accepted => "정착지 상점에서 첫 의뢰를 받았다.",
                    _ => "첫 원정의 정착지에 도착했다."
                };
            Console.WriteLine($"지난 기록 · {last}");
            Console.WriteLine($"지금 할 일 · {CurrentGoal()}");
            switch (Chapter.Progress.Stage)
            {
                case CampaignStage.Available:
                case CampaignStage.TagFound:
                    Chapter.VisitContact(clear: false);
                    return;
                case CampaignStage.Accepted:
                case CampaignStage.LedgerRead:
                    bool ledger = Chapter.Progress.Stage == CampaignStage.Accepted;
                    Console.WriteLine(ledger ? "1. 귀환 장부를 펼친다" : "1. 쉬운 던전 조사를 시작한다");
                    Console.WriteLine("0. 정착지로 돌아가기");
                    Console.WriteLine(OpeningCards.Hint);
                    var field = OpeningCards.FromSave(CurrentWorld(), player.Job);
                    while (true)
                    {
                        Console.Write("선택: ");
                        string? input = OpeningCards.Read(field);
                        if (input == null || input == "0") return;
                        if (input == "1") break;
                        Console.WriteLine("표시된 번호를 입력하세요.");
                    }
                    if (ledger) Chapter.VisitLedger();
                    else
                    {
                        StartBattle(DungeonDifficulty.Easy);
                        if (player.IsAlive()) Checkpoint();
                    }
                    return;
            }
            if (chapterTwo.Step < 4) VisitSecondChapter();
            else if (chapterThree.Step < 4)
                VisitThirdChapter();
            else OpenExpedition();
        }

        private void RecoverAfterDefeat()
        {
            Console.WriteLine("전투에서 쓰거나 얻은 물품과 경험치는 마지막 저장 시점으로 돌아갑니다.");
            while (true)
            {
                bool available = saveStore.TryLoad(out var restored, out var message);
                if (available && restored != null)
                {
                    string destination = retryField?.Dungeon is string dungeon
                        ? $"{dungeon} · 같은 난이도의 전투를 다시 시작합니다."
                        : SeasonConsole.RetryLocation(new SeasonJourney(restored.World.Season)) + " · 현장에서 행동을 다시 고릅니다.";
                    Console.WriteLine($"재도전 위치 · {destination}");
                    Console.WriteLine($"복원할 상태 · HP {restored.Player.Health}/{restored.Player.MaxHealth} · MP {restored.Player.Mana}/{restored.Player.MaxMana}");
                }
                else Console.WriteLine(message);
                Console.WriteLine("1. 마지막 안전 기록에서 재도전    2. 같은 기록의 정착지로    0. 종료");
                string? choice = Screen.ReadChoice();
                if (choice == null || choice == "0") { isRunning = false; return; }
                if (choice is not ("1" or "2"))
                {
                    Console.WriteLine("1은 재도전, 2는 정착지, 0은 종료입니다.");
                    continue;
                }
                if (!available || restored == null) continue;
                InitializeGameObjects(restored);
                Console.WriteLine($"마지막으로 확인한 목표 · {CurrentGoal()}");
                nextField = choice == "1" ? retryField?.Open ?? OpenCurrentField : null;
                return;
            }
        }

        private void VisitSecondChapter()
        {
            int lastStep = chapterTwo.Step;
            bool continueSearch = ChapterTwoConsole.Open(chapterTwo, Chapter.Progress, () =>
            {
                if (lastStep == 3 && chapterTwo.Step == 4 && player.Job != "육군 이등별")
                    player.EarnExperience(20);
                lastStep = chapterTwo.Step;
                Checkpoint();
            });
            if (continueSearch && CanContinueFromCheckpoint()) VisitThirdChapter();
        }

        private void VisitThirdChapter()
        {
            if (ChapterThreeConsole.Open(chapterThree, chapterTwo, Chapter.Progress.Recipient, Checkpoint) &&
                CanContinueFromCheckpoint())
                OpenExpedition();
        }

        private bool CanContinueFromCheckpoint()
        {
            if (saveWarning == null || SaveSession(out _)) return true;
            Console.WriteLine($"[저장 실패] {saveWarning}");
            return false;
        }

        private string NextChapterGoal()
        {
            if (Chapter.Progress.Stage != CampaignStage.Completed)
                return "‘마지막 점호’ 보고 후 정착지 7번에서 제2장이 열립니다.";
            bool crown = Chapter.Progress.Recipient == ReportTarget.Crown;
            return chapterTwo.Step switch
            {
                0 => crown ? "세른과 서고에서 급료 명부의 필적을 대조한다."
                           : "나루와 수로에서 구조 요청의 숨소리를 확인한다.",
                1 => crown ? "서고 증거 확보. 수로에서 두 번째 기록을 찾는다."
                           : "수로 증거 확보. 서고에서 두 번째 기록을 찾는다.",
                2 => "두 증거를 확보했다. 관리인의 증언을 공개할지 밀봉할지 결정한다.",
                3 => "판결을 기록했다. 전멸 공고의 문안을 바로잡는다.",
                _ => chapterTwo.Verdict == "public" ? "제2장 완료 · 증언 공개. 가족이 닫힌 수로의 옆길을 안내한다."
                                                    : "제2장 완료 · 증언 밀봉. 관리인이 다음 수문 통행을 약속했다."
            };
        }

        // 메인 게임 루프 메서드
        private void GameLoop()
        {
            // 게임 종료 전까지 계속 반복
            while (isRunning)
            {
                if (nextField is Action field)
                {
                    nextField = null;
                    field();
                    if (!player.IsAlive()) RecoverAfterDefeat();
                    continue;
                }
                DisplayMainMenu();

                // 사용자 선택에 따라 처리
                while (true)
                {
                    string? choice = Screen.ReadChoice();
                    if (choice == null) return;
                    if (ProcessMainMenuChoice(choice)) break;
                    Console.Write("선택: ");
                }
                if (isRunning && player.Health > 0)
                    Checkpoint();

                // 플레이어 사망 시 게임 종료
                if (player.Health <= 0)
                {
                    RecoverAfterDefeat();
                }
            }
        }

        // 메인 메뉴 표시 메서드
        private bool quickArrival;
        private bool isFirstTimeInMainMenu = true; // 메인 메뉴 첫 방문 여부 추적

        // DisplayMainMenu 메서드 수정
        // DisplayMainMenu 메서드 수정
        private void DisplayMainMenu()
        {
            string test = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio/Main.wav");
            Music.PlayMusic(test, 15);
            Screen.Clear();

            // 첫 방문 시에만 상세한 설명 출력
            if (quickArrival)
            {
                Dialogue.Say("arrival.brief", 0);
                quickArrival = false;
                isFirstTimeInMainMenu = false;
            }
            else if (isFirstTimeInMainMenu)
            {
                // 직업 확인하여 다른 메시지 출력
                if (player.Job == "육군 이등별")
                {
                    // 육군 이등별 분위기에 맞는 묘사
                    Screen.ForegroundColor = ConsoleColor.Green; // 밝은 군대 녹색으로 색상 변경
                    Dialogue.Play("settlement.armyArrival");
                }
                else
                {
                    // 기존 흉흉한 분위기 묘사 (기존 코드 유지)
                    Screen.ForegroundColor = ConsoleColor.DarkGray; // 어두운 회색 설정
                    Dialogue.Play("settlement.arrival");
                }

                // 첫 방문 표시를 false로 변경
                isFirstTimeInMainMenu = false;
            }
            else
            {
                // 두 번째 방문부터는 간략한 설명만 출력 (직업 분기 적용)
                if (player.Job == "육군 이등별")
                {
                    Screen.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("game.displayMainMenu.01", 0);
                    Dialogue.Say("game.displayMainMenu.02", 0);
                    Console.WriteLine("");
                    Screen.ResetColor();
                }
                else
                {
                    // 기존 간략 묘사 유지
                    Screen.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("game.displayMainMenu.03", 0);
                    Console.WriteLine("");
                    Screen.ResetColor();
                }
            }
            Screen.ResetColor(); // 색상 초기화

            bool army = player.Job == "육군 이등별";
            Screen.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(army ? "[제1원정대 군사 통제구역]" : "[제1원정대 정착지]");
            Screen.ResetColor();
            Console.WriteLine($"{player.Name} ({player.Job}) | 체력: {player.Health}/{player.MaxHealth} | 골드: {player.Gold}G");
            if (saveWarning != null) Console.WriteLine($"[저장 실패] {saveWarning}");
            if (returnNotice != null)
            {
                Console.WriteLine(returnNotice);
                returnNotice = null;
            }
            if (battle.LastSummary != null) Console.WriteLine($"최근 전투 · {battle.LastSummary}");
            Console.WriteLine("원하시는 행동을 선택하세요:");
            var ending = MainEnding.For(season.State);
            if (ending != null)
            {
                Console.WriteLine($"본편 완료 · 〈{ending.Title}〉");
                Console.WriteLine("E. 결말과 크레디트 다시 보기   12. 주민 부탁 보기");
            }
            else if (Chapter.Progress.Stage == CampaignStage.Available)
                Console.WriteLine("12. 첫 의뢰 받으러 가기 · 상점 연락 창구에서 ‘마지막 점호’ 수락");
            else
                Console.WriteLine(season.NextBook is {} nextBook ? $"12. 다음 장으로 · 제{nextBook.Number}장 {nextBook.Title}"
                    : $"12. 지금 할 일로 · {CurrentGoal()}");
            if (army)
            {
                Console.WriteLine("1. 작전 상태 확인   2. 장비 점검   3. 군수품 보급소");
                Console.WriteLine("4. 작전 구역 진입   5. 숙영지 이동   6. 야전수첩");
            }
            else
            {
                Console.WriteLine("1. 상태 보기   2. 인벤토리   3. 상점");
                Console.WriteLine("4. 던전 입장   5. 여관 가기   6. 야전수첩");
            }
            if (Chapter.Progress.Stage == CampaignStage.Completed) Console.WriteLine("7. 제2장 · 두 가지 필체");
            if (chapterTwo.Step == 4) Console.WriteLine("9. 제3장 · 이름 없는 길잡이");
            if (chapterThree.Step == 4) Console.WriteLine(ending == null ? "10. 원정 계속" : "10. 마지막 현장 돌아보기");
            Console.WriteLine("11. 등록소 분실물함 살피기   15. 주민과 대화   R. 주민 부탁");
            Console.WriteLine("13. 표시 설정   14. 지나온 장 회고");
            Console.WriteLine("P. 현재 원정의 장면 카드 열기");
            Console.WriteLine(army ? "8. 현재 기록 저장   0. 임무 종료" : "8. 현재 기록 저장   0. 게임 종료");
            Console.Write("선택: ");
        }
        private int secretCodeCount = 0;
        // 메인 메뉴 선택 처리 메서드 수정
        private bool ProcessMainMenuChoice(string choice)
        {
            if (choice.Trim().Equals("p", StringComparison.OrdinalIgnoreCase))
            {
                FieldCard.OpenSave(CurrentWorld(), player.Job);
                return false;
            }
            if (choice == "666")
            {
                secretCodeCount++;
                if (secretCodeCount >= 6) TrueEnding();
                else WaitForKeyPress();
                return true;
            }
            secretCodeCount = 0;
            if (choice.Trim().Equals("e", StringComparison.OrdinalIgnoreCase) && MainEnding.For(season.State) != null)
            {
                MainEnding.Show(season.State!, JourneyReview.Facts(Chapter.Progress, chapterTwo, chapterThree, season),
                    (key, line) => Dialogue.Show(key, line));
                Console.WriteLine("Enter. 정착지로 돌아가기");
                Console.ReadLine();
                return true;
            }
            if (choice.Trim().Equals("r", StringComparison.OrdinalIgnoreCase))
            {
                VisitRequestBoard(JourneyReview.Completed(Chapter.Progress, chapterTwo, chapterThree, season),
                    JourneyReview.Facts(Chapter.Progress, chapterTwo, chapterThree, season));
                return true;
            }
            if (!int.TryParse(choice, out int choiceNum) || choiceNum < 0 || choiceNum > 15)
            {
                Console.WriteLine("화면에 표시된 번호를 입력하세요.");
                return false;
            }

            // 이후 기존 switch 문과 동일
            switch (choiceNum)
            {
                case 1: // 상태 보기
                    Screen.Clear();
                    player.DisplayStatus();
                    WaitForKeyPress();
                    break;

                case 2: // 인벤토리
                    player.inventory.MainInventory();
                    break;

                case 3: // 상점
                    shop.ShopMenu();
                    break;

                case 4: // 던전 입장
                    EnterDungeon();
                    break;

                case 5: // 여관 가기
                    Rest();
                    break;

                case 6:
                    Chapter.OpenJournal(CurrentGoal(), NextChapterGoal(), () => ChapterThreeConsole.WriteJournal(chapterThree, chapterTwo));
                    break;
                case 7:
                    VisitSecondChapter();
                    break;
                case 8:
                    SaveSession(out string message);
                    Console.WriteLine(message);
                    WaitForKeyPress();
                    break;
                case 9:
                    VisitThirdChapter();
                    break;
                case 10:
                    if (chapterThree.Step == 4) OpenExpedition();
                    else Console.WriteLine("길잡이와 면담을 마치면 다음 원정이 열립니다.");
                    break;
                case 11:
                    OpenDispatchRegistry();
                    break;
                case 12:
                    if (MainEnding.For(season.State) != null)
                        VisitRequestBoard(JourneyReview.Completed(Chapter.Progress, chapterTwo, chapterThree, season),
                            JourneyReview.Facts(Chapter.Progress, chapterTwo, chapterThree, season));
                    else if (season.NextBook is {} nextBook)
                    {
                        if (season.StartNext(nextBook, () => SaveSession(out _))) OpenExpedition();
                        else Console.WriteLine("저장하지 못해 이전 장에 머뭅니다.");
                    }
                    else OpenCurrentField();
                    break;
                case 13: PlaySettings.Open(); break;
                case 14: JourneyReview.Open(Chapter.Progress, chapterTwo, chapterThree, season); break;
                case 15:
                    VisitResidents(JourneyReview.Completed(Chapter.Progress, chapterTwo, chapterThree, season),
                        JourneyReview.Facts(Chapter.Progress, chapterTwo, chapterThree, season));
                    break;
                case 0: // 게임 종료
                    ConfirmExit();
                    break;
            }
            return true;
        }

        // 던전 입장 메서드
        // Game.cs의 EnterDungeon() 메서드 수정
        private void EnterDungeon()
        {
            string test = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio/battlestart.wav");
            Music.PlayMusic(test);
            Screen.Clear();

            // 육군 이등별 직업에 따라 다른 타이틀과 메뉴 표시
            if (player.Job == "육군 이등별")
            {
                Screen.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("========================================");
                Console.WriteLine("        작전 구역 진입 허가서          ");
                Console.WriteLine("========================================");
                Screen.ResetColor();

                Console.WriteLine("\n투입할 작전 구역을 선택하십시오:");
                Console.WriteLine("1. 제1작전구역[최전방] (위험도: 하)");
                Console.WriteLine("2. 제2소탕작전[종심침투] (위험도: 중)");
                Console.WriteLine("3. 제3원정지[적지소탕전] (위험도: 상)");
                Console.WriteLine("0. 작전 취소 및 복귀");
            }
            else
            {
                // 기존 일반 직업 메뉴 유지
                Screen.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("========================================");
                Console.WriteLine("              던전 입장                 ");
                Console.WriteLine("========================================");
                Screen.ResetColor();

                Console.WriteLine("\n입장할 던전을 선택하세요:");
                Console.WriteLine("1. 쉬운 던전 (레벨 1-5)");
                Console.WriteLine("2. 보통 던전 (레벨 6-10)");
                Console.WriteLine("3. 어려운 던전 (레벨 11-15)");
                Console.WriteLine("0. 뒤로 가기");
            }

            Console.Write("\n선택: ");
            string choice = Screen.ReadChoice();

            switch (choice)
            {
                case "1": // 쉬운 던전 / 제1작전구역
                    StartBattle(DungeonDifficulty.Easy);
                    break;

                case "2": // 보통 던전 / 제2소탕작전
                    StartBattle(DungeonDifficulty.Normal);
                    break;

                case "3": // 어려운 던전 / 제3원정지
                    StartBattle(DungeonDifficulty.Hard);
                    break;

                case "0": // 뒤로 가기 / 작전 취소
                    return;

                default:
                    // 육군 이등별 직업에 따라 메시지 변경
                    if (player.Job == "육군 이등별")
                    {
                        Console.WriteLine("경고: 유효하지 않은 작전 코드입니다. 재입력 바랍니다.");
                    }
                    else
                    {
                        Console.WriteLine("잘못된 선택입니다. 다시 선택해주세요.");
                    }
                    WaitForKeyPress();
                    break;
            }
        }

        // 던전 난이도 열거형
        private enum DungeonDifficulty
        {
            Easy,
            Normal,
            Hard
        }

        public int rewardGold;
        public List<Monster> monstersInBattle = new();

        private void StartBattle(DungeonDifficulty difficulty)
        {
            string destination = difficulty switch
            {
                DungeonDifficulty.Easy => "쉬운 던전",
                DungeonDifficulty.Normal => "보통 던전",
                _ => "어려운 던전"
            };
            retryField = (() =>
            {
                StartBattle(difficulty);
                if (player.IsAlive()) Checkpoint();
            }, destination);
            string encounter = difficulty.ToString().ToLowerInvariant();
            if (FightEncounter(encounter) && difficulty == DungeonDifficulty.Easy)
                Chapter.OnEasyVictory();
        }

        internal bool FightEncounter(string encounterId)
        {
            Music.PlayMusic(Path.Combine(AppContext.BaseDirectory, "Audio/battlemain.wav"));
            monstersInBattle = encounters.Roll(encounterId, random);
            // 기존 던전은 마지막 개체에서 추첨한 골드를 전투 한 번에 지급한다.
            rewardGold = monstersInBattle[^1].RewardGold;

            // 전투 시작 메시지
            Screen.Clear();

            if (player.Job == "육군 이등별")
            {
                Console.WriteLine($"\n적 세력 {monstersInBattle.Count}개체 발견. 교전 개시!");
                Console.WriteLine("작전 수행 준비 완료. 선제 공격 권한 부여됨.");
            }
            else
            {
                Console.WriteLine($"\n총 {monstersInBattle.Count}마리의 몬스터가 등장했습니다!\n");
            }

            // 전투 실행
            return battle.StartField(encounters.ForecastFor(encounterId), season.State?.Facts,
                encounters.NextForecastFor(encounterId));
        }

        // 휴식 메서드
        // 휴식 메서드
        private void Rest()
        {
            string test = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio/hotelshop.wav");
            Music.PlayMusic(test); // 배경 음악 재생

            while (true)
            {
                Screen.Clear();

                // === 여관 간판 ASCII 아트 추가 ===
                Screen.ForegroundColor = ConsoleColor.DarkYellow; // 간판 색상 설정
                Console.OutputEncoding = Encoding.UTF8;                                                   // verbatim string literal (@) 사용하여 이스케이프 시퀀스 무시
                Screen.Art(@"
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⠟⠛⠉⠈⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡟⣣⣀⡀⠀⢀⣼⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⠁⡴⢶⠆⠀⣿⠶⢾⣿⣧⠈⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡏⠂⠀⠀⠀⢀⣿⡄⠀⣼⡇⢸⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣡⠀⠀⣀⣉⣽⣷⡴⢿⡇⢸⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣄⡈⠉⠙⠻⢏⣰⣾⣷⣾⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣷⣴⣶⣶⣿⣿⢟⣷⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⢛⣯⢟⡛⢋⣥⣾⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣧⠞⡠⠀⢸⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⢀⠀⣼⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⠀⣼⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡇⣼⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⡿⣿⣿⣿⣿⣿⠿⣻⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⢰⣇⣀⠀⢉⣵⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣾⣿⣿⣾⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⢻⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣾⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿⣿
");
                // Game.cs - Rest 메서드의 ASCII 아트 이후 부분만 수정
                // ASCII 아트 출력 후 계속되는 코드:

                Screen.ResetColor(); // 색상 초기화
                Console.WriteLine(); // 아트 아래에 한 줄 띄우기

                // === 여관 진입 후 분기 ===
                // 육군 이등별 직업인 경우
                if (player.Job == "육군 이등별")
                {
                    Screen.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("game.rest.01", 0);
                    Screen.ResetColor();

                    Screen.ForegroundColor = ConsoleColor.Cyan;
                    Dialogue.Say("game.rest.02", 40);
                    Dialogue.Say("game.rest.03", 40);
                    Dialogue.Say("game.rest.04", 40);
                    Screen.ResetColor();

                    // === 선택지 표시 ===
                    Console.WriteLine("\n선택하십시오:");
                    Console.WriteLine("1. 휴식 취하기 (무료)");
                    Console.WriteLine("2. 식당 이용하기");
                    Console.WriteLine("3. 귀환 장부 확인");
                    Console.WriteLine("0. 복귀하기");
                }
                // 일반 직업인 경우
                else
                {
                    // === 여관 진입 묘사 강화 ===
                    Screen.ForegroundColor = ConsoleColor.DarkGray; // 묘사 색상 변경 (어두운 회색)
                    Dialogue.Say("game.rest.05", 20);
                    Dialogue.Say("game.rest.06", 20);
                    Dialogue.Say("game.rest.07", 20);
                    Screen.ResetColor();

                    // === 여관 주인 초기 대사 ===
                    Screen.ForegroundColor = ConsoleColor.DarkCyan; // 여관 주인 색상 변경 (어두운 청록)
                    Dialogue.Say("game.rest.08", 40);
                    Dialogue.Say("game.rest.09", 40);
                    Dialogue.Say("game.rest.10", 40);
                    Screen.ResetColor();

                    // === 선택지 표시 ===
                    Console.WriteLine("\n무엇을 하겠나:");
                    Console.WriteLine("1. 잠시 눈 붙이기 (100G)");
                    Console.WriteLine("2. 이른바 '식당'이라는 곳");
                    Console.WriteLine("3. 귀환 장부 확인");
                    Console.WriteLine("0. 이 불길한 곳에서 나가기");
                }
                Console.Write("\n선택: ");
                string choice = Screen.ReadChoice();

                switch (choice)
                {
                    case "3":
                        Chapter.VisitLedger();
                        break;
                    case "1": // 휴식
                        Screen.Clear();
                        int restCost = player.Job == "육군 이등별" ? 0 : 100; // 육군 이등별은 무료

                        // --- 골드 부족 시 (일반 직업만 해당) ---
                        if (player.Job != "육군 이등별" && player.Gold < restCost)
                        {
                            Screen.ForegroundColor = ConsoleColor.DarkCyan;
                            Dialogue.Say("game.rest.11", 40);
                            Dialogue.Say("game.rest.12", 40);
                            Screen.ResetColor();
                            WaitForKeyPress();
                            continue;
                        }

                        // --- 골드 지불 (육군 이등별은 무료) ---
                        if (player.Job == "육군 이등별" || player.SpendGold(restCost))
                        {
                            int oldHealth = player.Health;
                            int oldMana = player.Mana;
                            player.Health = player.MaxHealth;
                            player.Mana = player.MaxMana;

                            // --- 휴식 묘사 ---
                            if (player.Job == "육군 이등별")
                            {
                                Screen.ForegroundColor = ConsoleColor.DarkGray;
                                Dialogue.Say("game.rest.13", 20);
                                Dialogue.Say("game.rest.14", 20);
                                Dialogue.Say("game.rest.15", 20);
                                Screen.ResetColor();

                                // --- 휴식 후 여관 주인 대사 ---
                                Screen.ForegroundColor = ConsoleColor.Cyan;
                                Dialogue.Say("game.rest.16", 40);
                                Dialogue.Say("game.rest.17", 40);
                                Dialogue.Say("game.rest.18", 40);
                                Screen.ResetColor();
                            }
                            else
                            {
                                Screen.ForegroundColor = ConsoleColor.DarkGray;
                                Dialogue.Say("game.rest.19", 20);
                                Dialogue.Say("game.rest.20", 20);
                                Dialogue.Say("game.rest.21", 20);
                                Dialogue.Say("game.rest.22", 20);
                                Screen.ResetColor();

                                // --- 휴식 후 여관 주인 대사 ---
                                Screen.ForegroundColor = ConsoleColor.DarkCyan;
                                Dialogue.Say("game.rest.23", 40);
                                Dialogue.Say("game.rest.24", 40);
                                Screen.ResetColor();
                            }

                            Console.WriteLine($"\n체력: {oldHealth} -> {player.Health}/{player.MaxHealth}");
                            Console.WriteLine($"마나: {oldMana} -> {player.Mana}/{player.MaxMana}");
                        }
                        WaitForKeyPress();
                        break;

                    case "2": // 식당
                        Screen.Clear();

                        if (player.Job == "육군 이등별")
                        {
                            // --- 식당 준비 안됨 (육군 이등별) ---
                            Screen.ForegroundColor = ConsoleColor.DarkGray;
                            Dialogue.Say("game.rest.25", 0);
                            Screen.ResetColor();

                            Screen.ForegroundColor = ConsoleColor.Cyan;
                            Dialogue.Say("game.rest.26", 40);
                            Dialogue.Say("game.rest.27", 40);
                            Dialogue.Say("game.rest.28", 40);
                            Dialogue.Say("game.rest.29", 40);
                            Screen.ResetColor();

                            // 비상 식량(포션) 지급
                            foreach (Item item in items)
                            {
                                if (item.Type == JobOption.Potion && item.Name == "엘릭서" && !item.isBuy)
                                {
                                    item.isBuy = true;
                                    player.inventory.Add(item);
                                    Console.WriteLine($"\n비상 식량 지급: {item.Name}");
                                    break;
                                }
                            }
                        }
                        else
                        {
                            // --- 식당 묘사 (일반 직업) ---
                            Screen.ForegroundColor = ConsoleColor.DarkGray;
                            Dialogue.Say("game.rest.30", 20);
                            Dialogue.Say("game.rest.31", 20);
                            Dialogue.Say("game.rest.32", 20);
                            Screen.ResetColor();

                            // --- 식당 관련 여관 주인 대사 ---
                            Screen.ForegroundColor = ConsoleColor.DarkCyan;
                            Dialogue.Say("game.rest.33", 40);
                            Dialogue.Say("game.rest.34", 40);
                            Dialogue.Say("game.rest.35", 40);
                            Dialogue.Say("game.rest.36", 40);
                            Screen.ResetColor();
                        }
                        WaitForKeyPress();
                        break;

                    case "0": // 나가기
                        Screen.Clear();

                        if (player.Job == "육군 이등별")
                        {
                            Screen.ForegroundColor = ConsoleColor.Cyan;
                            Dialogue.Say("game.rest.37", 40);
                            Dialogue.Say("game.rest.38", 40);
                            Dialogue.Say("game.rest.39", 40);
                            Screen.ResetColor();
                        }
                        else
                        {
                            Screen.ForegroundColor = ConsoleColor.DarkCyan;
                            Dialogue.Say("game.rest.40", 40);
                            Dialogue.Say("game.rest.41", 40);
                            Dialogue.Say("game.rest.42", 40);
                            Screen.ResetColor();
                        }
                        Music.StopMusic(); // 음악 정지
                        WaitForKeyPress();
                        return; // 메인 메뉴로

                    default: // 잘못된 입력
                        Screen.Clear();

                        if (player.Job == "육군 이등별")
                        {
                            Screen.ForegroundColor = ConsoleColor.Cyan;
                            Dialogue.Say("game.rest.43", 40);
                            Dialogue.Say("game.rest.44", 40);
                            Screen.ResetColor();
                        }
                        else
                        {
                            Screen.ForegroundColor = ConsoleColor.DarkCyan;
                            Dialogue.Say("game.rest.45", 40);
                            Dialogue.Say("game.rest.46", 40);
                            Screen.ResetColor();
                        }
                        WaitForKeyPress();
                        break;
                }
            }
        }
        private void TrueEnding()
        {
            Screen.Clear();
            Music.StopMusic();



            Console.WriteLine();
            Dialogue.Say("game.trueEnding.01", 40);
            Console.WriteLine();
            Dialogue.Say("game.trueEnding.02", 40);
            Dialogue.Say("game.trueEnding.03", 40);
            Console.WriteLine();
            Dialogue.Say("game.trueEnding.04", 40);
            Console.WriteLine();
            Dialogue.Say("game.trueEnding.05", 40);
            Console.WriteLine();
            Dialogue.Say("game.trueEnding.06");
            Dialogue.Say("game.trueEnding.07", 40);
            Console.WriteLine();
            Console.Write("[Y/N] ");

            ConsoleKey key = Console.ReadKey(true).Key;

            if (key == ConsoleKey.Y)
            {
                Console.OutputEncoding = Encoding.UTF8;
                Screen.Clear();
                Music.StopMusic();
                string test = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio/HighNoon.mp3");
                Screen.Art(@"
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡀⣀⢄⢄⢠⣀⢠⣠⣠⢠⡀⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⣄⡮⣞⣯⢯⡯⡯⣗⡷⣯⣞⣞⣟⣾⣺⢶⣄⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⢴⢽⣺⣽⣻⣺⢯⣯⣟⣷⣻⣗⣿⣺⣳⣻⣞⣟⣞⡷⣄⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⡾⡽⡯⣷⣳⣟⡾⣟⣾⡽⣾⣳⣟⣾⣽⣞⣷⣳⢯⣷⣻⢽⡆⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡮⡿⡽⣯⢷⣻⣞⣿⢽⣷⣻⣯⡷⣟⣾⣞⡷⣗⣯⢷⣳⢯⣟⡾⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢐⢿⣽⣻⡽⣯⡷⣿⢽⣻⣞⣷⢯⣟⣿⣺⢷⣟⣯⢯⣟⣞⣯⢷⡻⡆⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠨⣟⣞⣷⣻⡽⣾⣻⡽⣗⣿⣺⢿⣽⣺⢽⢯⡷⡯⣟⣞⡮⣯⢯⢯⡇⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠠⠢⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠨⣯⢷⣻⢾⣝⡷⣳⡯⣗⣗⣯⣻⣺⢮⢫⢯⢯⢯⡳⡳⣯⡳⣯⣳⠁⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢈⢂⠢⠀⠀⠀⠀⠀⠀⢀⢀⢀⠠⢨⢺⢿⡽⡳⢵⡻⡽⡽⡯⣾⡺⡪⠗⢇⠪⣯⡻⣽⠽⡌⢞⡮⡳⡳⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡀⡂⠢⠡⡑⠄⠅⠅⢅⢑⢐⢐⠄⠕⢔⢕⢏⢗⢕⢕⢕⢕⣵⣬⡢⡑⡌⡌⠢⡑⣕⡼⣮⣕⠨⡐⠌⠌⡇⡂⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡀⡂⠢⠨⡈⠢⠨⠨⠨⠨⢐⢐⢐⠠⠡⠡⠑⡔⣵⡣⡑⢅⢕⢝⡷⣗⠯⢪⢪⠪⢈⠪⡪⣟⢷⡫⡑⠌⠌⡐⡕⠠⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⢀⢂⢂⠪⡈⠢⠨⠨⠨⠨⠨⢈⢂⢂⠂⠁⠁⠀⠀⢝⣞⢎⢎⠢⠡⠡⠡⠡⢑⢐⢕⢑⠠⢁⢂⠂⠅⡂⡂⠅⠅⠢⠡⠁⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⢀⢀⢂⢂⢂⢂⠢⡑⠌⠌⠌⠌⠌⠌⢌⢐⢐⠠⠁⠀⠀⠀⠀⠈⢪⢣⢣⢣⠡⠡⠡⢁⢂⢢⢣⢑⠨⢐⢐⠨⢐⢐⠠⠡⠡⠡⠁⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⠀⢠⣪⢞⢐⢐⢐⢐⠐⢄⢑⠌⠌⠌⠌⠌⠌⢌⠂⢎⠢⠁⠀⠀⠀⠀⠀⠀⠀⠁⢣⢣⢑⢅⢑⢐⢀⠣⡪⠢⡑⡑⡐⠨⢐⢐⠨⠨⠨⠐⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⠀⠀⠀⢠⡳⣝⢌⠢⡂⡂⡢⠡⡑⠄⠅⡅⠅⠕⠝⠕⠥⠑⠀⠁⠀⠀⠀⠀⠀⠀⠀⠀⠀⠈⢎⢆⢂⢂⢂⠢⡑⢌⡂⡂⡂⡂⠅⡂⡂⠌⠌⠌⠌⣆⢄⢄⢄⢄⢄⢄⢄⢄⢄⢄⢄⣀⢀⢀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⢠⡠⡤⡳⣝⢮⡳⡵⣰⢰⢸⡸⡘⠈⠈⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠱⡱⡑⠔⢄⢑⢜⢜⢘⢌⢊⢊⢂⢂⠂⠅⠅⠅⠅⠸⡸⡸⡸⡸⡸⡸⡸⡸⡸⡜⣜⢜⢜⢜⢬⢣⢣⢣⢱⢐⢄⢀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⣗⢵⡹⣝⢮⡳⣝⢮⡳⣝⢎⠂⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠘⢜⢜⢔⢐⢐⢅⠑⢄⢑⢐⠐⠄⠅⠅⠅⠅⠅⡕⡕⣕⢇⢧⢳⡱⡕⣝⢜⢎⢮⢪⡣⡫⡎⡮⣪⢪⡪⡪⡪⡢⡱⡠⡀⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⣯⡳⣝⢮⡳⣝⢮⡳⡝⣎⠂⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡀⣄⣧⡣⡱⡰⡐⡑⢔⢐⠐⠌⠌⠌⠌⠌⠌⡔⡕⣕⢵⢹⢜⢵⢱⡹⣜⢵⡹⡪⡇⡗⣝⢮⡺⡸⡪⡎⠎⠮⡪⡪⡪⡢⣑⢢⢀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀
⡷⡽⡮⡳⣝⢮⡳⣝⢜⡼⡀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡀⡀⠀⠀⠀⢠⣰⢼⣞⣟⣞⢾⡜⡎⡮⡪⡪⡢⡣⡑⠅⠅⠅⡅⣇⢗⣝⢜⢎⢮⡳⡝⡮⡺⣜⢮⣪⢳⢝⡜⡎⡇⢇⢕⢌⢌⠪⡢⡢⡨⡘⢜⢜⢌⢊⢎⢆⢄⠀⠀⠀⠀⠀⠀⠀
⡯⡯⡺⣕⣕⡳⡝⡮⡺⡸⠁⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢀⢔⡕⣇⢯⢆⡦⣪⢗⣟⣗⣗⢷⣝⣗⡯⡷⣕⡕⡅⡕⣐⢌⣌⢮⡪⡳⣕⢧⢳⡱⣝⢵⢝⢮⢎⣗⢕⡧⡳⣝⢕⢕⢕⢜⢜⢜⢜⢜⢜⢜⢌⢆⢊⠢⡑⡕⡕⡕⡕⡕⣕⢀⠀⠀⠀⠀⠀
⡯⡯⣫⢞⡮⣞⢮⢎⠃⠀⠀⠀⠀⡀⡀⡀⢀⢰⡸⡸⡸⡪⡲⡪⣎⢧⡫⣺⡸⣕⢽⢕⢯⡺⡵⣯⣗⢗⣗⢽⢝⣗⡽⣝⡮⣳⢝⢮⡳⡝⣞⢜⢮⡳⣝⢮⡳⣝⢵⡳⣕⢯⡺⣝⢎⢎⢎⢎⢪⢪⢪⢪⢢⢱⢡⠱⡑⡰⡑⡐⡘⢼⢸⢘⢜⢜⡲⡠⠀⠀⠀⠀
⡿⣝⢮⡳⣝⢮⡳⡁⡀⣄⡦⣞⡮⣞⢮⡪⣝⢵⡫⣞⡜⡮⡪⡣⡳⣕⢽⢜⢮⡺⣜⢕⢗⢽⡹⡮⡯⣷⣕⢯⡳⡵⣝⢞⣎⢗⢽⡱⣝⢮⢎⡗⡧⣫⢮⡳⣝⢮⡳⣝⡮⣗⡽⡪⡪⡪⡪⡪⣢⡣⡣⡣⡢⡱⡱⡱⡱⡰⡨⡢⡨⡘⡎⡆⢕⢕⢕⢕⢅⠀⠀⠀
⣟⢮⡳⣝⢮⡳⣝⢮⢾⣕⢯⣳⡫⡯⡷⣝⡎⣟⣞⢜⡮⣫⣗⣝⢮⡪⡎⣗⢧⡫⣎⢗⡝⡮⣪⢳⢝⡵⡯⣗⣝⢮⡪⡳⣕⢯⡳⣝⢮⡳⡵⣹⡪⣳⡳⣝⢮⢗⣯⣳⣝⢷⢽⡪⡪⡪⡪⡪⡪⡪⡪⡪⡪⡪⡪⡂⡊⡪⡪⡪⡢⡢⠱⡕⡕⡕⡕⡇⡇⡇⠄⠀
⡯⣗⢽⣪⡳⣝⢾⣝⣗⢟⣧⢳⡻⡮⣎⢷⢝⡮⡾⣕⢽⡪⣞⣮⡳⣝⢮⡪⡳⣝⢮⡳⣝⢮⢎⡗⣝⢮⡫⣗⢯⣞⢮⢳⡱⣣⢳⢕⢗⣝⢞⡼⣪⡳⣝⢮⢯⢯⣞⣞⢾⢽⣫⢎⢎⢜⢜⢜⢜⢜⢜⢜⢜⢜⢜⢜⢔⢌⢪⠪⡊⠎⠌⠺⡐⡕⡕⡇⡇⡇⡇⡄
⢽⡳⣝⢮⡺⡮⣗⢿⢮⢯⣺⣕⢯⡻⣮⡳⣝⢮⢯⢮⡳⣝⢼⡪⣟⣮⡳⣝⣝⢮⡳⣝⢮⡳⣳⢝⢮⡪⣺⢸⢵⢝⣗⢧⡫⣎⢮⢳⡱⡣⣏⢞⢮⡺⡵⣫⢯⣗⢷⢽⡽⡯⣷⠨⡢⡱⡱⡱⡱⢑⢑⠑⢕⢕⢕⠕⢕⢁⠂⡇⢕⢕⢠⡣⡣⡣⡫⣪⢪⢪⢪⢪
⣳⢝⣞⡽⣪⣟⢮⢯⢯⣗⣗⡵⡳⣝⢮⡻⣮⡳⣕⢇⢯⡪⡳⣝⢞⢮⢯⢗⣗⣗⣝⢮⡳⣝⢮⡫⡷⣝⢮⡣⡳⡕⣗⢽⡺⣪⢮⡣⣫⢺⡪⣏⢗⡽⣝⣞⣗⡽⣽⢽⣽⣫⢯⢧⡱⣱⢣⢣⢑⢰⣳⣱⠐⢸⢨⠀⠪⠗⢡⢣⢣⢂⢯⡺⡸⡸⡜⡜⡜⡜⡜⡔
⡽⣳⢽⣺⣳⢳⢽⢽⢕⣗⢗⣯⢯⣪⡳⣕⢗⢽⡳⡽⣕⡝⡮⡺⣝⢮⡫⡯⣺⡺⣮⡳⣝⢮⡳⣝⢽⡺⣳⢽⢵⢝⣜⢎⢮⢳⡳⣝⢮⡺⡜⡮⡳⣝⢞⡮⣞⡽⣞⣟⡞⡮⡯⣳⢵⢸⢱⢕⢕⢔⡐⡐⠌⠎⠎⡂⠅⠢⠪⢢⢣⠡⡑⡙⢮⢪⢪⢪⢪⢪⢪⢪
⣞⢮⣗⣗⢗⡽⣵⡫⡯⣺⢵⢝⡽⣞⣞⢮⡳⡵⣝⢽⡺⡪⡮⡳⡕⣗⢝⡞⡼⡪⣗⢯⣗⣗⣝⢮⡳⣝⢮⡫⡯⡻⣮⣳⢽⣸⡪⣎⢧⡳⣝⢮⡫⡮⣳⢝⡮⣯⢳⢣⢣⡫⣞⡷⣝⢎⢎⢎⢊⠂⠄⢈⠈⠂⢁⠠⠀⠀⠀⡸⡨⡸⡸⡸⡨⢪⡪⡪⡪⡪⡪⡪
⣗⣟⣞⢮⡳⣝⣞⢞⣽⣪⡳⣝⢮⡳⡽⣳⢯⣺⣪⡳⡽⣝⢮⡫⡯⣪⡳⣝⢮⡫⡮⡳⣕⢗⣗⢷⢝⡮⡳⣝⢮⣫⢺⣪⡻⡺⡮⣗⣗⡽⣪⢗⡽⣪⣗⡯⣟⢜⢜⢜⢜⢎⡮⡻⣮⢣⢣⢇⡢⠨⢐⠠⢀⠈⡀⢀⠀⢀⢁⢎⢎⢮⢪⢪⢪⠢⡳⣕⢵⡱⣕⣕
⢞⡼⣪⢗⣝⢮⡺⣝⢞⡮⣞⢮⡳⣝⢮⡫⡯⣗⡷⣝⣞⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡫⡮⡳⣕⢯⡳⣫⢯⢮⡳⣕⢗⢵⢝⣝⢮⡳⣳⡫⡯⡯⣯⢷⣳⣟⢜⢎⢎⢧⡣⡫⡺⣝⢮⢻⣪⢏⢾⣌⡢⠨⢀⠂⠄⠄⢐⢰⢸⢸⢸⡸⡕⡕⡕⡕⡽⡯⣗⢯⢞⢮
⠣⠫⢮⢳⢕⢯⢮⡳⣝⢮⣳⡳⣝⢮⡳⣝⢮⣳⣝⡷⣯⡳⣝⢮⡳⣝⢮⡳⣝⢮⣳⢝⡮⣫⢎⡗⣝⢮⡫⣗⢽⡪⡯⣪⡳⣕⢗⣝⢮⡺⡽⡽⣺⢯⡷⣏⢎⢇⢇⢇⢇⢊⠪⡪⣏⢧⡳⡝⣗⢽⢝⡗⣖⢴⢱⢸⢸⢸⢸⢸⡸⡸⡪⡪⡪⡪⣹⢽⣺⣪⢮⣣
⠀⠀⠀⠀⠁⠉⠃⠫⠺⠕⡗⠽⡪⢗⠝⠎⠓⠑⠁⠉⠈⠈⠈⡳⣝⢮⡳⣝⢮⡳⣝⢵⣻⣪⢗⡽⣪⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣕⢯⡺⡽⡽⡽⣯⣟⡮⡪⡎⡎⡎⡎⡦⡑⠌⢌⢓⢝⢞⢮⢪⡣⣫⢪⢮⢝⢵⢱⢱⡱⣱⡹⡸⡪⡮⡺⣜⢼⡸⡰⡪⡪⢮
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢸⢮⡳⣝⢮⡳⣝⢮⡳⣕⢗⢯⢯⣳⢽⣪⢗⡽⡸⣕⢝⢮⡳⣝⢮⡳⣝⡽⡽⣽⣳⣟⡮⡪⡎⡇⣇⢇⢏⢞⡮⡢⡂⡂⠢⢉⠒⠕⢕⢵⢱⢝⢜⢮⢣⢫⢎⡞⡮⣳⢕⡕⡕⡕⡝⡮⣣⡫⣪
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢸⣕⢟⡮⣳⢝⡮⡳⣝⢮⡳⣝⢮⡺⣝⢞⡽⣺⢽⣪⢗⢧⡫⣎⢗⣝⢮⡺⣝⣗⣿⣺⡽⣜⢎⢎⡎⡎⣎⢺⡪⡝⡎⡪⡈⡂⠌⠌⠄⡑⡑⢝⠪⠣⡣⡣⡣⡣⡣⡣⡻⣜⢜⢜⢜⡎⡖⡝⢮
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠘⣮⡳⡽⡵⣫⣞⢽⣪⡳⣝⢮⡳⣝⢮⡳⣝⢵⡫⣞⢽⣳⣝⡮⣳⢕⡗⣝⢞⣞⢾⢽⣻⡾⣕⢇⢯⢪⢪⢺⢜⢊⢂⢂⢂⠂⠅⠅⠅⡂⡂⡂⠌⠠⠘⡜⡜⡜⡜⡜⡜⡜⣗⢵⡱⡹⣜⢜⢵
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⣗⢽⡪⡯⣳⡳⣝⡮⣞⢵⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣕⢗⣝⢗⡽⣮⡳⣝⢮⡫⡯⡷⣟⡯⡪⡢⡢⡑⡐⡐⡐⡐⡐⡐⠨⠨⠨⢐⢐⢐⠠⠁⠌⠠⢱⢱⢱⢱⢱⢱⢱⢝⡕⣝⢼⢸⢸⢸
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⡪⣗⢽⢝⡮⣺⢕⡯⣺⢕⡯⣺⢵⢝⢮⡳⣝⢮⡳⣝⢮⡳⣕⢯⡺⣺⡪⡯⣳⢯⢯⢯⢿⡽⣾⢜⢜⢔⢔⢐⢐⢐⠐⠌⠌⠌⢌⢂⢂⠢⠨⠨⠨⢈⢪⢪⢪⢪⢪⢪⢪⢇⢇⢇⢇⢇⢇⢗
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⣪⡳⡽⣕⢯⡺⣕⢯⡺⣕⢯⢞⡽⣝⡵⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⢎⢯⡺⣝⢽⢽⢽⢽⢯⣪⢪⢪⢢⢂⢂⠢⠡⠡⠡⡑⡐⡐⠄⠅⠅⢅⢑⣴⢣⢣⢣⢣⢣⢣⢳⡣⡣⡣⡣⡣⡳⠑
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢜⢮⡫⣞⢵⡫⣞⢵⡫⣞⢽⢕⡯⡺⡮⣳⢝⡮⣳⢝⣞⢮⡳⣝⢮⢮⡳⡳⣝⢮⡫⡯⡯⣻⡯⣿⢙⢜⡘⢔⢅⠅⠅⢅⢑⢐⠐⠌⠌⡌⣜⢮⡻⡣⡣⣣⢣⣣⣇⢧⡳⡱⡱⡱⡑⠁⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢪⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡫⣞⢵⡫⣞⢵⡫⡮⣳⢝⡮⣳⡳⣝⢵⡳⡳⣝⢽⡺⣳⣻⡽⣗⢕⢗⢕⢕⢑⢕⢔⣐⢔⡕⡕⡇⡗⡕⡕⡝⡜⡜⡜⡜⣜⢮⢳⢙⢎⢆⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢸⡪⣗⢽⡪⣗⢽⡪⣗⢽⡪⣗⢽⣪⡳⣝⢞⢮⡳⣝⣝⢮⡳⣝⢮⡺⣕⢯⡺⣝⢮⡳⣝⢵⣳⡻⣗⡧⣣⣣⢧⡳⣕⢧⡣⡇⡇⡇⡇⡇⡇⡇⢇⢇⢇⢧⣳⢱⢑⠱⡡⢱⣑⠀⠀⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠘⡮⣳⢝⡮⣳⢝⡮⣳⢝⣞⢮⡳⡵⣝⢮⣫⡳⣝⢮⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣳⢽⡫⡪⡪⡺⣝⢮⡳⣕⢧⡳⣱⢹⠸⡜⡜⢜⢜⣜⢮⡳⣽⣪⢪⢢⢊⠂⡧⡣⡂⠀⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢯⡺⣕⢯⡺⣕⢯⢞⡵⣳⢝⡮⡯⡺⣕⢗⣝⢮⡳⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡟⡐⢜⡮⣫⡺⣜⢞⢮⡳⣕⢵⢱⢹⢐⠈⡂⠕⡵⡳⡽⣺⢽⡎⡎⣖⢕⠌⢇⢧⠡⠀⠀
⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⠀⢸⢮⡳⣝⣞⢵⣫⢗⡽⣪⢗⡽⣪⢯⢮⡳⣕⢯⡺⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⡳⣝⢮⣟⠌⢜⡼⣪⢳⢹⡪⡯⣳⢝⢮⡳⣱⢱⠁⠀⠀⡂⠌⡺⢜⢮⢯⢷⡕⣕⡳⡱⡡⡣⡫⡂⠀

");
                Console.WriteLine();
                Dialogue.Say("game.trueEnding.08", 40);
                Dialogue.Say("game.trueEnding.09", 40);
                Console.WriteLine();
                Dialogue.Say("game.trueEnding.10", 40);
                Dialogue.Say("game.trueEnding.11", 40);
                Console.WriteLine();
                Music.PlayMusic(test, 0, true);
                Dialogue.Say("game.trueEnding.12", 40);
                Dialogue.Say("game.trueEnding.13");
                Console.WriteLine();
                Screen.ForegroundColor = ConsoleColor.DarkMagenta;
                Dialogue.Say("game.trueEnding.14", 40);
                Screen.ResetColor();
                Console.WriteLine();

                Console.ReadKey(true);
            }
            else
            {
                Screen.Clear();
                Dialogue.Say("game.trueEnding.15");
                Console.WriteLine();
                Console.ReadKey(true);
            }

            isRunning = false;
        }
        // 게임 종료 확인 메서드
        private void ConfirmExit()
        {
            Screen.Clear();
            Console.WriteLine("정말로 게임을 종료하시겠습니까?");
            Console.WriteLine("1. 예");
            Console.WriteLine("2. 아니오");

            Console.Write("\n선택: ");
            string choice = Screen.ReadChoice();

            if (choice == "1")
            {
                if (!SaveSession(out string message))
                {
                    Console.WriteLine(message);
                    Console.WriteLine("1. 저장하지 않고 종료   0. 정착지로 돌아가기");
                    if (Screen.ReadChoice() != "1")
                        return;
                }
                isRunning = false;
                Console.WriteLine("게임을 종료합니다. 이용해 주셔서 감사합니다!");
            }
            // 다른 입력은 모두 취소로 처리
        }

        // 키 입력 대기 메서드
        public void WaitForKeyPress()
        {
            Console.WriteLine("\n계속하려면 아무 키나 누르세요...");
            Console.ReadKey(true); // true는 키 입력을 화면에 표시하지 않음

            // 키 입력 후 버퍼를 비웁니다
            if (!Program.FastText) ClearKeyboardBuffer();

        }
    }
}
