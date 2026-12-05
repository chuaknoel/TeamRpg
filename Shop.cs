using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Numerics;
using NAudio.Wave;
using System.ComponentModel.Design;

namespace TeamRpg
{

    public class Shop
    {
        // 상점 방문 여부 확인 변수
        public bool FirstVisit { get; set; } = true;

        public void ShopMenu()
        {
            while (true)
            {
                string test = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Audio/hotelshop.wav");
                Music.PlayMusic(test);

                Console.OutputEncoding = Encoding.UTF8;
                Console.Clear();
                string asciiArt = @"

//@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@&##B#&&#BBBB#&@@@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@&@BGPG#GYJ5BGBBBG#&@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@&P?~?J!~~7YY5GB5G#@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@&J^^::^~^~JY55?5P&@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@5~7J5J!JGPGBGJYG&@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@Y!77J?^Y#J?Y5P?YB#@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@B~:::^^Y#G??5P!JB&@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@J~^^~?PBB55P57Y&@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@@5~7??JPBGGGY75@@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@@@5?!!?Y55PGPG5#@@@@@@@@@@@@@@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@@@@&Y~?55G##&&###GBGGB@@@@@@@@&@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@@@@@&##G!75GPGBBB#G5GPPYJPPB##&&@@@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@@@@@&BB57YPB7!777JJ?5G5G5YJY5YY5PGGPB&@@@@@@@@@@@
//@@@@@@@@@@@@@@@@@@@##GP5PP7JGGJ~~!~!!7PG5GYY?J55GBBBBBBBGP&@@@@@@@@@
//@@@@@@@@@@@@@@@@@G?Y5PGGBJ?PPP~~~~~~?BBYYBPJ?YGBB###GYBGBG5@@@@@@@@@
//@@@@@@@@@@@@@@@B?~~5GBBBG7?G5?^~~^!YGG5J5#PYYBGB#PJ7~?BBB#PB@@@@@@@@
//@@@@@@@@@@@@@GJ~::!5G#B#J!JG5J^^~?PPPY7YPGPG#GBP!^::7BBG#BBP&@@@@@@@
//@@@@@@@@@@@@Y!!~:7!YB#BG!~YP55~75PPGY7?5GGGBGGJ^:^::G&GG#B#B&@@@@@@@
//@@@@@@@@@@@P:Y!::Y~J#G#P~~YGYG5PPGBB77?PGBGP?~.:^:~5&#PB#B###@@@@@@@
//@@@@@@@@@@@!:??.:?J5#B#G!~JG5GGGBB#B7??PG#5~::..^?P#BGYGGB#&B@@@@@@@
//@@@@@@@@@@P^:~Y!:!5GBBBB5?JPBBBBBB#G7??5BB!.::^~!GGBG?Y#5P#&#&@@@@@@
//@@@@@@@@@Y~7~^!J?!7B####G5GP5GBB##B5?YYJ7^:::.?YYGBG?J#B7G&#B#@@@@@@
//@@@@@@@@#~^5?JYY55YPGGBBBBBBB#BB5!!!??~~::^^::75PB5?JBB7?&&#B#@@@@@@
//@@@@@@@5~^:!YP5Y!7PY55JJY5PPGGBJ::^^?~::^^:?!!7BB?!PBBJ7B@&#GB@@@@@@
//@@@@@@B^!7?~~7??JPGGPJ7?YPYYY5B~.::^~?J!::~~75GB?!P#PJ!5&@&#BB@@@@@@
//@@@@@@B~!?7^7!?5GGBGBBGYPP555G5^::^~^~YY^^?7?BB77PB5Y?JB&&&&BB&@@@@@
//@@@@@@@?:^^~~5GPPP57?5BGBBGGPB5!^:^~!~!YJJJ?J#Y7GGPPY!5&&&&#BB#@@@@@
//@@&@@@@P~^~?GP5BBBG????YG&&&#BBY~^~~77JJ??PBGPJGGBB5!!B@@&&##B#@@@@@
//@@@@@@@@P7Y#&P5B###PY5PG#&#&&@@&G777GP?!~5&&B5PB##57!G@@@&&B###@@@@@
//@@@@@@@@@@BJPBGB#&@&&@@@&&&&&@@&@BY7YG5Y!Y&&#GG#B577G@@@@&&B##B@@@@@
//@@@@@@@@@@@57?YB&@&BBBBGPGGGB#BGGB&YJ5PPYG&##BGGY7!G@@@@@&#B&#B@@@@@";
                Console.ForegroundColor = ConsoleColor.DarkGreen;

                // 육군 이등별 여부에 따라 다른 대사 출력
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine();
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("shop.shopMenu.01", 0);
                    Console.ResetColor();

                    Console.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("shop.shopMenu.02");
                    Dialogue.Say("shop.shopMenu.03");
                    Dialogue.Say("shop.shopMenu.04");
                    Console.ResetColor();
                }
                else // 일반 직업인 경우 기존 대사
                {
                    // 첫 방문 여부에 따라 다른 대사 출력
                    if (FirstVisit)
                    {
                        Dialogue.Say("shop.shopMenu.05");
                        FirstVisit = false;
                    }
                    else
                    {
                        Dialogue.Say("shop.shopMenu.06");
                    }

                    // 공통 대사
                    Dialogue.Say("shop.shopMenu.07");
                    Dialogue.Say("shop.shopMenu.08");
                    Dialogue.Say("shop.shopMenu.09");
                }
                Console.ResetColor();

                // 메뉴 옵션 표시 - 육군 이등별인 경우 다른 텍스트
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine("\n1. 무기고");
                    Console.WriteLine("2. 방어구 창고");
                    Console.WriteLine("3. 보급품");
                    Console.WriteLine("4. 특수 작전 정보");
                    Console.WriteLine("0. 복귀하기");
                }
                else
                {
                    Console.WriteLine("\n1. 무기 상점");
                    Console.WriteLine("2. 방어구 상점");
                    Console.WriteLine("3. 잡화 상점");
                    Console.WriteLine("4. 의뢰...? (낡은 전단지)");
                    Console.WriteLine("0. 나가기");
                }

                Console.Write("\n선택: ");
                string input = Console.ReadLine();

                if (input == "1")
                {
                    WeaponShop();
                }
                else if (input == "2")
                {
                    ArmorShop();
                }
                else if (input == "3")
                {
                    HaberDasheryShop();
                }

                else if (input == "4")
                {
                    Game.Instance.Chapter.VisitContact();
                }
                else if (input == "0")
                {
                    Console.Clear();

                    // 육군 이등별 직업일 때 다른 메시지 표시
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.shopMenu.10");
                        Dialogue.Say("shop.shopMenu.11");
                        Dialogue.Say("shop.shopMenu.12");
                        Console.ResetColor();
                    }
                    else
                    {
                        // 기존 코드 유지
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.shopMenu.13");
                        Console.ResetColor();
                    }

                    Music.StopMusic();
                    Console.ReadKey(); // 임시로 ReadKey 사용
                    break;
                }
                else
                {
                    Console.Clear();

                    // 육군 이등별 직업일 때 다른 메시지 표시
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.shopMenu.14");
                        Dialogue.Say("shop.shopMenu.15");
                        Console.ResetColor();
                    }
                    else
                    {
                        // 기존 코드 유지
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.shopMenu.16");
                        Console.ResetColor();
                    }

                    Console.ReadKey(); // 임시로 ReadKey 사용
                }
            }
        }
        private CancellationTokenSource idleTalkTokenSource; //비동기 작업을 중간에 멈추기 위해 사용하는 객체
        private Random random = new Random();
        private List<Item> items;
        private Player player;
        private Inventory inventory;

        public Shop(List<Item> items, Player player)
        {
            this.items = items;
            this.player = player;
        }
        public bool TryBuyPotion(Item item)
        {
            if (item.Type != JobOption.Potion || !items.Contains(item))
                return false;

            bool freeSupply = player.Job == "육군 이등별";
            if (!freeSupply && player.Gold < item.Gold)
                return false;

            if (!freeSupply)
                player.Gold -= item.Gold;

            item.isBuy = true;
            player.inventory.Add(item.PurchasedCopy());
            return true;
        }

        public bool TrySellItem(Item item)
        {
            if (player.IsEquipped(item) || !player.inventory.Contains(item))
                return false;

            Item? catalogItem = items.FirstOrDefault(entry => entry.Type == item.Type && entry.Name == item.Name);
            if (catalogItem == null)
                return false;

            player.inventory.Remove(item);
            catalogItem.isBuy = player.inventory.Any(owned => owned.Type == item.Type && owned.Name == item.Name);
            if (player.Job != "육군 이등별")
                player.Gold += catalogItem.Gold / 2;

            return true;
        }

        private async Task IdleTalkAsync(CancellationToken token)
        {
            string[] talk = { "shop.idle.1", "shop.idle.2", "shop.idle.3", "shop.idle.4", "shop.idle.5", "shop.idle.6", "shop.idle.7", "shop.idle.8" };

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(7000, token);//7초마다

                    if (!token.IsCancellationRequested)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Dialogue.Say(talk[random.Next(talk.Length)], 0);
                        Console.ResetColor();
                    }
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
        public void WeaponShop()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.DarkGreen; // 상점 주인 색상

                // 육군 이등별 직업 여부에 따라 다른 대사 출력
                if (player.Job == "육군 이등별")
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("shop.weaponShop.01", 0);
                    Console.ResetColor();

                    Console.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("shop.weaponShop.02");
                    Dialogue.Say("shop.weaponShop.03");
                    Dialogue.Say("shop.weaponShop.04");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 무기 지급받기");
                    Console.WriteLine("2. 무기 반납하기");
                    Console.WriteLine("0. 돌아가기");
                }
                else // 일반 직업 대사
                {
                    Console.ForegroundColor = ConsoleColor.DarkGreen;
                    Dialogue.Say("shop.weaponShop.05");
                    Dialogue.Say("shop.weaponShop.06");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 아이템 구매");
                    Console.WriteLine("2. 아이템 판매");
                    Console.WriteLine("0. 돌아가기");
                }

                Console.Write("\n선택: ");
                string input1 = Console.ReadLine();

                if (input1 == "1") { WeaponBuy(); }
                else if (input1 == "2") { WeaponSell(); }
                else if (input1 == "0") { return; }
                else
                {
                    Console.Clear();

                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.weaponShop.07");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.weaponShop.08");
                        Console.ResetColor();
                    }
                    Console.ReadKey(); // 임시
                }
            }
        }

        public void WeaponBuy()
        {
            string currentPrompt = player.Job == "육군 이등별" ?
                "\n지급받을 무기 번호: " : "\n구매할 아이템 번호: "; // 메시지 변경

            while (true)
            {
                Console.Clear();
                Console.WriteLine($"보유 골드:{player.Gold} G");
                Console.WriteLine("\n[아이템 목록]");

                var weaponItems = items
                    .Where(item => (item.Type == JobOption.Gladiator ||
                                   item.Type == JobOption.Hunter ||
                                   item.Type == JobOption.Assassin) &&
                                   // 육군 이등별이 아니면 K2소총을 표시하지 않음
                                   (player.Job == "육군 이등별" || item.Job != "육군 이등별")).ToList();

                // 아이템 목록 표시 (이전 답변 포맷 유지)
                for (int i = 0; i < weaponItems.Count; i++)
                {
                    Item item = weaponItems[i];
                    Console.ForegroundColor = item.isBuy ? ConsoleColor.DarkGray : ConsoleColor.White;
                    Console.Write($"{i + 1}. ");
                    Console.Write($"{item.Name,-15}");
                    Console.ResetColor();
                    Console.Write($"| ");
                    if (item.Attack > 0) Console.ForegroundColor = ConsoleColor.Red;
                    else if (item.Defense > 0) Console.ForegroundColor = ConsoleColor.Blue;
                    Console.Write($"{(item.Attack > 0 ? $"공격력 +{item.Attack}" : $"방어력 +{item.Defense}"),-12}");
                    Console.ResetColor();
                    Console.Write($"| ");
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.Write($"{item.Gold + " G",-10}");
                    Console.ResetColor();
                    Console.WriteLine($"{(item.isBuy ? (player.Job == "육군 이등별" ? " [지급 완료]" : " [구매 완료]") : "")}");
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"   └ {item.Description}");
                    Console.ResetColor();
                    Console.WriteLine();
                }

                Console.WriteLine("0. 나가기");
                Console.Write(currentPrompt); // 저장된 프롬프트 출력

                // IdleTalkAsync 시작하기
                idleTalkTokenSource = new CancellationTokenSource();
                var idleTask = IdleTalkAsync(idleTalkTokenSource.Token);

                // 사용자 입력 대기
                string input = Console.ReadLine();

                // 사용자 입력 후 IdleTalkAsync 취소
                idleTalkTokenSource.Cancel();

                // --- 이하 입력 처리 로직 ---
                if (input == "0") break;

                if (int.TryParse(input, out int choice) && choice >= 1 && choice <= weaponItems.Count)
                {
                    Item item = weaponItems[choice - 1];

                    if (item.isBuy)
                    {
                        Console.Clear();
                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.weaponBuy.01");
                            Dialogue.Say("shop.weaponBuy.02");
                            Console.ResetColor();
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.DarkGreen;
                            Dialogue.Say("shop.weaponBuy.03");
                            Dialogue.Say("shop.weaponBuy.04");
                            Console.ResetColor();
                        }
                        Console.ReadKey(); // 임시
                        continue;
                    }

                    if ((item.Type == JobOption.Gladiator || item.Type == JobOption.Hunter || item.Type == JobOption.Assassin) &&
                        item.Job != player.Job && item.Job != "공용" && player.Job != "육군 이등별") // 육군 이등별은 모든 무기 사용 가능
                    {
                        Console.Clear();
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.weaponBuy.05", 30, player.Job);
                        Dialogue.Say("shop.weaponBuy.06");
                        Console.ResetColor();
                        Console.ReadKey(); // 임시
                        continue;
                    }

                    // 육군 이등별은 무기를 공짜로 받음
                    if (player.Job == "육군 이등별" || player.SpendGold(item.Gold))
                    {
                        Console.Clear();
                        item.isBuy = true;
                        player.inventory.Add(item);

                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.weaponBuy.07", 30, item.Name);
                            Dialogue.Say("shop.weaponBuy.08");
                            Console.ResetColor();
                            Console.WriteLine($"\n({item.Name} 지급 완료)");
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.DarkGreen;
                            Dialogue.Say("shop.weaponBuy.09", 30, item.Name);
                            Dialogue.Say("shop.weaponBuy.10");
                            Console.ResetColor();
                            Console.WriteLine($"\n({item.Name} 구매 완료)");
                        }
                        Console.ReadKey(); // 임시
                    }
                    else
                    {
                        Console.Clear();
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.weaponBuy.11");
                        Dialogue.Say("shop.weaponBuy.12");
                        Console.ResetColor();
                        Console.ReadKey(); // 임시
                        continue;
                    }
                }
                else
                {
                    Console.Clear();
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.weaponBuy.13");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.weaponBuy.14");
                        Console.ResetColor();
                    }
                    Console.ReadKey(); // 임시
                    continue;
                }
            }
        }

        private void WeaponSell()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Yellow;

                // 직업에 따라 다른 타이틀 표시
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine("무기 반납 메뉴");
                }
                else
                {
                    Console.WriteLine("아이템 판매 메뉴");
                }
                Console.ResetColor();

                List<Item> buyItems =
                player.inventory.Where(item => item.isBuy && !player.IsEquipped(item) && (item.Type == JobOption.Gladiator || item.Type == JobOption.Hunter || item.Type == JobOption.Assassin)).ToList();

                if (buyItems.Count == 0)
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.weaponSell.01");
                        Dialogue.Say("shop.weaponSell.02");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.01", 0);
                    }
                    Console.ReadKey();
                    return;
                }

                for (int i = 0; i < buyItems.Count; i++)
                {
                    var item = buyItems[i];
                    if (player.Job == "육군 이등별")
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 반납 가능");
                    }
                    else
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 판매가: {item.Gold / 2} Gold");
                    }
                }
                Console.WriteLine("0. 나가기");

                // 직업에 따라 다른 프롬프트 표시
                if (player.Job == "육군 이등별")
                {
                    Console.Write("반납할 무기 번호 입력: ");
                }
                else
                {
                    Console.Write("판매할 아이템 번호 입력: ");
                }

                string input = Console.ReadLine();

                if (int.TryParse(input, out int sellchoice))
                {
                    if (sellchoice == 0)
                    {
                        return;
                    }
                    if (sellchoice >= 1 && sellchoice <= buyItems.Count)
                    {
                        Item sellitem = buyItems[sellchoice - 1];
                        if (player.IsEquipped(sellitem))
                        {
                            if (player.Job == "육군 이등별")
                            {
                                Console.ForegroundColor = ConsoleColor.Green;
                                Dialogue.Say("shop.weaponSell.03");
                                Dialogue.Say("shop.weaponSell.04");
                                Console.ResetColor();
                            }
                            else
                            {
                                Dialogue.Say("shop.counter.02", 0);
                                Dialogue.Say("shop.counter.03", 0);
                            }
                            Console.ReadKey();
                            continue;
                        }
                        int previousGold = player.Gold;
                        if (!TrySellItem(sellitem))
                            continue;
                        int sellgold = player.Gold - previousGold;

                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.weaponSell.05", 30, sellitem.Name);
                            Dialogue.Say("shop.weaponSell.06");
                            Console.ResetColor();
                            Console.WriteLine($"\n({sellitem.Name} 반납 완료)");
                        }
                        else
                        {
                            Console.WriteLine($"({sellitem.Name}을(를) {sellgold} Gold에 판매했습니다.)");
                            Dialogue.Say("shop.counter.04", 0);
                        }
                        Console.ReadKey();
                    }
                    else
                    {
                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.weaponSell.07");
                            Console.ResetColor();
                        }
                        else
                        {
                            Dialogue.Say("shop.counter.05", 0);
                        }
                        Console.ReadKey();
                    }
                }
                else
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.weaponSell.08");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.06", 0);
                    }
                    Console.ReadKey();
                }
            }
        }

        public void ArmorShop()
        {
            while (true)
            {
                Console.Clear();

                // 육군 이등별 직업 여부에 따라 다른 대사 출력
                if (player.Job == "육군 이등별")
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("shop.armorShop.01", 0);
                    Console.ResetColor();

                    Console.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("shop.armorShop.02");
                    Dialogue.Say("shop.armorShop.03");
                    Dialogue.Say("shop.armorShop.04");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 방어구 지급받기");
                    Console.WriteLine("2. 방어구 반납하기");
                    Console.WriteLine("0. 돌아가기");
                }
                else // 일반 직업 대사
                {
                    Console.ForegroundColor = ConsoleColor.DarkGreen;
                    Dialogue.Say("shop.armorShop.05");
                    Dialogue.Say("shop.armorShop.06");
                    Dialogue.Say("shop.armorShop.07");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 아이템 구매");
                    Console.WriteLine("2. 아이템 판매");
                    Console.WriteLine("0. 돌아가기");
                }

                Console.Write("\n선택: ");
                string input1 = Console.ReadLine();

                if (input1 == "1") { ArmorBuy(); }
                else if (input1 == "2") { ArmorSell(); }
                else if (input1 == "0") { return; }
                else
                {
                    Console.Clear();

                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.armorShop.08");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.armorShop.09");
                        Console.ResetColor();
                    }
                    Console.ReadKey(); // 임시
                }
            }
        }

        public void ArmorBuy()
        {
            string currentPrompt = player.Job == "육군 이등별" ?
                "\n지급받을 방어구 번호: " : "\n구매할 아이템 번호: "; // 메시지 변경

            while (true)
            {
                Console.Clear();
                Console.WriteLine($"보유 골드:{player.Gold} G");
                Console.WriteLine("\n[아이템 목록]");

                var armorItems = items
                    .Where(item => item.Type == JobOption.Amor).ToList();

                // 아이템 목록 표시
                for (int i = 0; i < armorItems.Count; i++)
                {
                    Item item = armorItems[i];
                    Console.ForegroundColor = item.isBuy ? ConsoleColor.DarkGray : ConsoleColor.White;
                    Console.Write($"{i + 1}. ");
                    Console.Write($"{item.Name,-15}");
                    Console.ResetColor();
                    Console.Write($"| ");
                    if (item.Attack > 0) Console.ForegroundColor = ConsoleColor.Red;
                    else if (item.Defense > 0) Console.ForegroundColor = ConsoleColor.Blue;
                    Console.Write($"{(item.Attack > 0 ? $"공격력 +{item.Attack}" : $"방어력 +{item.Defense}"),-12}");
                    Console.ResetColor();
                    Console.Write($"| ");
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.Write($"{item.Gold + " G",-10}");
                    Console.ResetColor();
                    Console.WriteLine($"{(item.isBuy ? (player.Job == "육군 이등별" ? " [지급 완료]" : " [구매 완료]") : "")}");
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"   └ {item.Description}");
                    Console.ResetColor();
                    Console.WriteLine();
                }

                Console.WriteLine("0. 나가기");
                Console.Write(currentPrompt);

                // IdleTalkAsync 시작
                idleTalkTokenSource = new CancellationTokenSource();
                var idleTask = IdleTalkAsync(idleTalkTokenSource.Token);

                // 사용자 입력 대기
                string input = Console.ReadLine();

                // 사용자 입력 후 IdleTalkAsync 취소
                idleTalkTokenSource.Cancel();

                if (input == "0") break;

                if (int.TryParse(input, out int choice) && choice >= 1 && choice <= armorItems.Count)
                {
                    Item item = armorItems[choice - 1];

                    if (item.isBuy)
                    {
                        Console.Clear();
                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.armorBuy.01");
                            Dialogue.Say("shop.armorBuy.02");
                            Console.ResetColor();
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.DarkGreen;
                            Dialogue.Say("shop.armorBuy.03");
                            Dialogue.Say("shop.armorBuy.04");
                            Console.ResetColor();
                        }
                        Console.ReadKey();
                        continue;
                    }

                    // 방어구는 직업 제한이 없으므로 해당 확인 생략

                    // 육군 이등별은 방어구를 공짜로 받음
                    if (player.Job == "육군 이등별" || player.SpendGold(item.Gold))
                    {
                        Console.Clear();
                        item.isBuy = true;
                        player.inventory.Add(item);

                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.armorBuy.05", 30, item.Name);
                            Dialogue.Say("shop.armorBuy.06");
                            Console.ResetColor();
                            Console.WriteLine($"\n({item.Name} 지급 완료)");
                        }
                        else
                        {
                            Console.ForegroundColor = ConsoleColor.DarkGreen;
                            Dialogue.Say("shop.armorBuy.07", 30, item.Name);
                            Dialogue.Say("shop.armorBuy.08");
                            Console.ResetColor();
                            Console.WriteLine($"\n({item.Name} 구매 완료)");
                        }
                        Console.ReadKey();
                    }
                    else
                    {
                        Console.Clear();
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.armorBuy.09");
                        Dialogue.Say("shop.armorBuy.10");
                        Console.ResetColor();
                        Console.ReadKey();
                        continue;
                    }
                }
                else
                {
                    Console.Clear();
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.armorBuy.11");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.armorBuy.12");
                        Console.ResetColor();
                    }
                    Console.ReadKey();
                    continue;
                }
            }
        }

        private void ArmorSell()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Yellow;

                // 직업에 따라 다른 타이틀 표시
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine("방어구 반납 메뉴");
                }
                else
                {
                    Console.WriteLine("아이템 판매 메뉴");
                }
                Console.ResetColor();

                List<Item> buyItems = player.inventory.Where(item => item.isBuy && !player.IsEquipped(item) && item.Type == JobOption.Amor).ToList();

                if (buyItems.Count == 0)
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.armorSell.01");
                        Dialogue.Say("shop.armorSell.02");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.01", 0);
                    }
                    Console.ReadKey();
                    return;
                }

                for (int i = 0; i < buyItems.Count; i++)
                {
                    var item = buyItems[i];
                    if (player.Job == "육군 이등별")
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 반납 가능");
                    }
                    else
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 판매가: {item.Gold / 2} G");
                    }
                }

                Console.WriteLine("0. 나가기");

                // 직업에 따라 다른 프롬프트 표시
                if (player.Job == "육군 이등별")
                {
                    Console.Write("반납할 방어구 번호 입력: ");
                }
                else
                {
                    Console.Write("판매할 아이템 번호 입력: ");
                }

                string input = Console.ReadLine();

                if (int.TryParse(input, out int sellchoice))
                {
                    if (sellchoice == 0)
                    {
                        return;
                    }

                    if (sellchoice >= 1 && sellchoice <= buyItems.Count)
                    {
                        Item sellitem = buyItems[sellchoice - 1];
                        if (player.IsEquipped(sellitem))
                        {
                            if (player.Job == "육군 이등별")
                            {
                                Console.ForegroundColor = ConsoleColor.Green;
                                Dialogue.Say("shop.armorSell.03");
                                Dialogue.Say("shop.armorSell.04");
                                Console.ResetColor();
                            }
                            else
                            {
                                Dialogue.Say("shop.counter.02", 0);
                                Dialogue.Say("shop.counter.03", 0);
                            }
                            Console.ReadKey();
                            continue;
                        }
                        int previousGold = player.Gold;
                        if (!TrySellItem(sellitem))
                            continue;
                        int sellgold = player.Gold - previousGold;

                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.armorSell.05", 30, sellitem.Name);
                            Dialogue.Say("shop.armorSell.06");
                            Console.ResetColor();
                            Console.WriteLine($"\n({sellitem.Name} 반납 완료)");
                        }
                        else
                        {
                            Console.WriteLine($"({sellitem.Name}을(를) {sellgold} Gold에 판매했습니다.)");
                            Dialogue.Say("shop.counter.04", 0);
                        }
                        Console.ReadKey();
                    }
                    else
                    {
                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.armorSell.07");
                            Console.ResetColor();
                        }
                        else
                        {
                            Dialogue.Say("shop.counter.05", 0);
                        }
                        Console.ReadKey();
                    }
                }
                else
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.armorSell.08");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.06", 0);
                    }
                    Console.ReadKey();
                }
            }
        }

        public void HaberDasheryShop() // 잡화 상점 (포션 등)
        {
            while (true)
            {
                Console.Clear();

                // 육군 이등별 직업 여부에 따라 다른 대사 출력
                if (player.Job == "육군 이등별")
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Dialogue.Say("shop.haberDasheryShop.01", 0);
                    Console.ResetColor();

                    Console.ForegroundColor = ConsoleColor.Green;
                    Dialogue.Say("shop.haberDasheryShop.02");
                    Dialogue.Say("shop.haberDasheryShop.03");
                    Dialogue.Say("shop.haberDasheryShop.04");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 보급품 지급받기");
                    Console.WriteLine("2. 보급품 반납하기");
                    Console.WriteLine("0. 돌아가기");
                }
                else // 일반 직업 대사
                {
                    Console.ForegroundColor = ConsoleColor.DarkGreen;
                    Dialogue.Say("shop.haberDasheryShop.05");
                    Dialogue.Say("shop.haberDasheryShop.06");
                    Dialogue.Say("shop.haberDasheryShop.07");
                    Console.ResetColor();

                    Console.WriteLine("\n1. 아이템 구매");
                    Console.WriteLine("2. 아이템 판매");
                    Console.WriteLine("0. 돌아가기");
                }

                Console.Write("\n선택: ");
                string input1 = Console.ReadLine();

                if (input1 == "1") { haberdasheryBuy(); }
                else if (input1 == "2") { haberdasherySell(); }
                else if (input1 == "0") { return; }
                else
                {
                    Console.Clear();

                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.haberDasheryShop.08");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGreen;
                        Dialogue.Say("shop.haberDasheryShop.09");
                        Console.ResetColor();
                    }
                    Console.ReadKey(); // 임시
                }
            }
        }

        private void haberdasheryBuy()
        {
            while (true) // 아이템 구매 전용 루프
            {
                Console.Clear();

                // 직업에 따라 다른 화면 표시
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine($"보급품 신청 허가액: {player.Gold} G");
                }
                else
                {
                    Console.WriteLine($"보유 골드: {player.Gold} G");
                }
                Console.WriteLine();

                // 타이틀도 직업에 따라 다르게
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine("사용 가능 보급품 목록");
                }
                else
                {
                    Console.WriteLine("아이템 목록");
                }

                var potionItems = items
                    .Where(item => item.Type == JobOption.Potion).ToList(); //포션만 

                for (int i = 0; i < potionItems.Count; i++)
                {
                    var item = potionItems[i];
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.WriteLine($"{i + 1}. {item.Name} - {item.Gold}G");
                    Console.WriteLine(item.Description);
                    Console.ResetColor();
                }
                Console.WriteLine("0. 나가기");

                // 직업에 따라 다른 프롬프트 표시
                if (player.Job == "육군 이등별")
                {
                    Console.Write("지급받을 보급품 번호: ");
                }
                else
                {
                    Console.Write(Dialogue.Text("shop.counter.07"));
                }

                // 상점 주인 혼잣말 시작
                idleTalkTokenSource = new CancellationTokenSource();
                var idleTask = IdleTalkAsync(idleTalkTokenSource.Token);

                string input = Console.ReadLine();

                // 혼잣말 중지
                idleTalkTokenSource.Cancel();
                idleTask.Wait();

                if (input == "0")
                    break;

                if (int.TryParse(input, out int choice) && choice >= 1 && choice <= potionItems.Count)
                {
                    Item item = potionItems[choice - 1];

                    // 육군 이등별은 무료, 일반 직업은 골드 소비
                    if (TryBuyPotion(item))
                    {
                        Console.Clear();


                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.haberdasheryBuy.01", 30, item.Name);
                            Dialogue.Say("shop.haberdasheryBuy.02");
                            Console.ResetColor();
                            Console.WriteLine($"\n({item.Name} 지급 완료)");
                        }
                        else
                        {
                            Console.WriteLine($"{item.Name}를 구매했습니다!");
                            Dialogue.Say("shop.counter.08", 0);
                        }
                        Console.ReadKey();
                    }
                    else
                    {
                        Console.Clear();
                        Dialogue.Say("shop.counter.09", 0);
                        Dialogue.Say("shop.counter.10", 0);
                        Console.ReadKey();
                        continue;
                    }
                }
                else
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.Clear();
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.haberdasheryBuy.03");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.11", 0);
                        Dialogue.Say("shop.counter.12", 0);
                    }
                    Console.ReadKey();
                    continue;
                }
            }
        }

        private void haberdasherySell()
        {
            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Yellow;

                // 직업에 따라 다른 타이틀 표시
                if (player.Job == "육군 이등별")
                {
                    Console.WriteLine("보급품 반납 메뉴");
                }
                else
                {
                    Console.WriteLine("아이템 판매 메뉴");
                }
                Console.ResetColor();

                List<Item> buyItems = player.inventory.Where(item => item.Type == JobOption.Potion).ToList();

                if (buyItems.Count == 0)
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.haberdasherySell.01");
                        Dialogue.Say("shop.haberdasherySell.02");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.01", 0);
                    }
                    Console.ReadKey();
                    return;
                }

                for (int i = 0; i < buyItems.Count; i++)
                {
                    var item = buyItems[i];
                    if (player.Job == "육군 이등별")
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 반납 가능");
                    }
                    else
                    {
                        Console.WriteLine($"{i + 1}. {item.Name}  - 판매가: {item.Gold / 2} G");
                    }
                }
                Console.WriteLine("0. 나가기");

                // 직업에 따라 다른 프롬프트 표시
                if (player.Job == "육군 이등별")
                {
                    Console.Write("반납할 보급품 번호 입력: ");
                }
                else
                {
                    Console.Write("판매할 아이템 번호 입력: ");
                }

                string input = Console.ReadLine();

                if (int.TryParse(input, out int sellchoice))
                {
                    if (sellchoice == 0)
                    {
                        return;
                    }

                    if (sellchoice >= 1 && sellchoice <= buyItems.Count)
                    {
                        Item sellitem = buyItems[sellchoice - 1];
                        if (player.IsEquipped(sellitem))
                        {
                            if (player.Job == "육군 이등별")
                            {
                                Console.ForegroundColor = ConsoleColor.Green;
                                Dialogue.Say("shop.haberdasherySell.03");
                                Console.ResetColor();
                            }
                            else
                            {
                                Dialogue.Say("shop.counter.02", 0);
                                Dialogue.Say("shop.counter.03", 0);
                            }
                            Console.ReadKey();
                            continue;
                        }
                        int previousGold = player.Gold;
                        if (!TrySellItem(sellitem))
                            continue;
                        int sellgold = player.Gold - previousGold;

                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.haberdasherySell.04", 30, sellitem.Name);
                            Dialogue.Say("shop.haberdasherySell.05");
                            Console.ResetColor();
                            Console.WriteLine($"\n({sellitem.Name} 반납 완료)");
                        }
                        else
                        {
                            Console.WriteLine($"({sellitem.Name}을(를) {sellgold} Gold에 판매했습니다.)");
                            Dialogue.Say("shop.counter.04", 0);
                        }
                        Console.ReadKey();
                    }
                    else
                    {
                        if (player.Job == "육군 이등별")
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Dialogue.Say("shop.haberdasherySell.06");
                            Console.ResetColor();
                        }
                        else
                        {
                            Dialogue.Say("shop.counter.05", 0);
                        }
                        Console.ReadKey();
                    }
                }
                else
                {
                    if (player.Job == "육군 이등별")
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Dialogue.Say("shop.haberdasherySell.07");
                        Console.ResetColor();
                    }
                    else
                    {
                        Dialogue.Say("shop.counter.06", 0);
                    }
                    Console.ReadKey();
                }
            }
        }
    }
}
