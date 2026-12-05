using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace TeamRpg
{
    public class Inventory : List<Item>
    {

        private readonly Player player;

        // 생성자에서 플레이어 참조 설정
        public Inventory(Player playerRef)
        {
            player = playerRef;
        }
        public void MainInventory()
        {
            var messages = new List<string>();
            while (true)
            {
                Screen.Clear();
                Console.WriteLine("인벤토리");

                // 포션이 아닌 아이템 필터링
                var nonPotionItems = player.inventory.Where(item =>
                    item.Type != JobOption.Potion).ToList();

                if (nonPotionItems.Count == 0)
                {
                    Console.WriteLine("아무것도없음");
                    Console.WriteLine("Enter 또는 Esc. 메인메뉴로");
                    Screen.ReadChoice(escapeAsBack: true);
                    return;
                }

                for (int i = 0; i < nonPotionItems.Count; i++)
                {
                    var item = nonPotionItems[i];

                    string equipMark = "   ";
                    ConsoleColor? color = null;

                    if (player.equippedWeapon == item)
                    {
                        equipMark = "[E]";
                        color = ConsoleColor.Green;
                    }
                    else if (player.equippedArmor == item)
                    {
                        equipMark = "[E]";
                        color = ConsoleColor.Cyan;
                    }

                    string stat = item.Attack > 0 ? $"공격력+{item.Attack}" : $"방어력+{item.Defense}";

                    Console.Write($"{i + 1}.");

                    if (color.HasValue)
                        Screen.ForegroundColor = color.Value;

                    Console.Write(equipMark);

                    if (color.HasValue)
                        Screen.ResetColor();

                    Console.WriteLine($"{item.Name,-10}|{stat,-10}|{item.Description,-30}");
                }
                Console.WriteLine("0.메인메뉴 (Esc)");
                foreach (string message in messages) Console.WriteLine(message);
                messages.Clear();
                Console.Write("장착·해제할 아이템 번호: ");
                string? input = Screen.ReadChoice(escapeAsBack: true)?.Trim();

                if (input == null || input == "0") return;

                if (int.TryParse(input, out var index) && index >= 1 && index <= nonPotionItems.Count)
                {
                    Item selected = nonPotionItems[index - 1];
                    if (player.IsEquipped(selected))
                        player.UnequipItem(selected, messages.Add);
                    else if (!player.EquipItem(selected, messages.Add))
                        messages.Add("이 장비를 사용할 수 없습니다.");
                }
                else
                {
                    messages.Add("표시된 번호를 입력하세요.");
                }
            }
        }
    }
}
