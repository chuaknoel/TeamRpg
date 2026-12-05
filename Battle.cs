using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeamRpg
{
    public enum BattleAction { Attack, Skill, HealthPotion, ManaPotion }

    public class Battle
    {
        private enum TurnResult { Acted, Responded, Reselect }
        private readonly Player player = Game.Instance.player;
        internal string? LastSummary { get; private set; }

        public bool Start() => StartField(null, null);

        internal bool StartField(EncounterCatalog.Forecast? forecast, IReadOnlyDictionary<string,string>? facts,
            EncounterCatalog.Forecast? nextForecast = null)
        {
            var monsters = Game.Instance.monstersInBattle;
            if (monsters.Count == 0)
                return false;
            var knownKeys = monsters.Select(m => "적/" + m.Name).ToHashSet();
            if (forecast != null) knownKeys.Add("예고/" + forecast.Tell);
            bool compact = PlaySettings.Current.CompactBattles && knownKeys.All(Dialogue.HasEncounter);
            int startingHp = player.Health;
            int startingXp = player.Experience;
            int startingGold = player.Gold;
            int potions = player.GetPotionCount("HP") + player.GetPotionCount("MP");
            if (PlaySettings.Current.CompactBattles && !compact)
                Console.WriteLine("처음 보는 적 또는 예고 · 상세 전투로 진행합니다.");

            int selectedIndex = 0;
            while (player.Health > 0 && !monsters.All(monster => monster.Health <= 0))
            {
                if (forecast != null)
                {
                    string phaseKey = "예고/" + forecast.Tell;
                    compact &= Dialogue.HasEncounter(phaseKey);
                    knownKeys.Add(phaseKey);
                }
                ConsoleKey key;
                if (monsters[selectedIndex].Health <= 0)
                    selectedIndex = monsters.FindIndex(m => m.Health > 0);
                bool singleTarget = monsters.Count(m => m.Health > 0) == 1;
                do
                {
                    if (!compact) Screen.Clear();
                    if (forecast?.FirstSupport("preview", facts) is { } preview)
                    {
                        Console.WriteLine(preview.Text);
                        Console.WriteLine($"미리 본 반격 · {forecast.Tell} (위력 {forecast.Power})");
                    }
                    if (compact && singleTarget) Console.Write("[간결 전투] ");
                    Console.WriteLine(singleTarget ? "남은 대상 한 마리 · 행동을 고르세요." : "공격할 몬스터를 선택하세요 (↑ ↓, 엔터):\n");
                    
                    for (int i = 0; i < monsters.Count; i++)
                    {
                        Monster monster = monsters[i];
                        // 체력이 0이하인 몬스터는 회색으로 표시
                        if (monster.Health <= 0)
                        {
                            Screen.ForegroundColor = ConsoleColor.DarkGray;
                        }
                        //선택 색상 변경
                        if (i == selectedIndex)
                        {
                            Screen.ForegroundColor = ConsoleColor.Yellow;
                            Console.Write("▶ ");
                        }
                        else
                        {
                            Console.Write("  ");
                        }

                        Console.WriteLine($"{monster.Name} (체력: {monster.Health}, 공격력: {monster.Attack})");
                        Screen.ResetColor();
                    }

                    // 키 입력 대기
                    key = singleTarget ? ConsoleKey.Enter : Console.ReadKey(true).Key;
                    if (key == ConsoleKey.S) PlaySettings.Open();

                    //방향키대로 입력
                    //아래키
                    if (key == ConsoleKey.DownArrow)
                    {
                        int nextIndex = selectedIndex;
                        do
                        {
                            //임시변수로 저장
                            nextIndex++;
                        } while (nextIndex < monsters.Count &&
                                 monsters[nextIndex].Health <= 0);

                        // 살아있는 몬스터면 이동
                        if (nextIndex < monsters.Count)
                            selectedIndex = nextIndex;
                    }

                    //위키
                    else if (key == ConsoleKey.UpArrow)
                    {
                        int prevIndex = selectedIndex;
                        do
                        {
                            prevIndex--;
                        } while (prevIndex >= 0 &&
                                 monsters[prevIndex].Health <= 0);

                        // 살아있는 몬스터면 이동
                        if (prevIndex >= 0)
                            selectedIndex = prevIndex;
                    }

                } while (key != ConsoleKey.Enter);

                // 선택된 몬스터
                Monster target = monsters[selectedIndex];
                Console.WriteLine($"\n선택한 대상 · {target.Name}\n");

                Console.WriteLine($"{player.Name}의 체력: {player.Health}, {target.Name}의 체력: {target.Health}\n");

                bool sheltered = forecast?.IsSheltered(facts) == true;
                if (forecast?.FirstSupport("shield", facts) != null)
                    Console.WriteLine("동료·특기 효과 · 이번 반격 피해 0");
                else if (forecast?.FirstSupport("reduce", facts) is { } aid)
                    Console.WriteLine($"동료 효과 · 이번 반격 위력 -{aid.Reduction}");
                TurnResult result = PlayerTurn(target, forecast, sheltered, !singleTarget);
                if (result == TurnResult.Reselect) continue;
                selectedIndex = 0;
                if (target.Health <= 0)
                {
                    Screen.ForegroundColor = ConsoleColor.Red;
                    Console.Write($"\n{target.Name}");
                    Screen.ResetColor();
                    Console.Write("이(가) 사망했습니다.\n");
                }
                if (monsters.Any(monster => monster.Health > 0))
                {
                    if (forecast == null) EnemyTurn(monsters, compact);
                    else
                    {
                        forecast.Resolve(player, result == TurnResult.Responded, facts);
                        if (!compact && player.IsAlive()) Game.Instance.WaitForKeyPress();
                    }
                }
                forecast = nextForecast;
                nextForecast = null;
            }

            // 모든 몬스터가 죽었는지 다시 확인
            if (player.Health > 0 && monsters.All(monster => monster.Health <= 0))
            {
                Screen.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("축하합니다! 전투에서 승리했습니다.");
                Screen.ResetColor();

                player.EarnGold(Game.Instance.rewardGold);
                player.EarnExperience(10);
                //Console.WriteLine($"{Game.Instance.rewardGold}G를 획득했습니다!");

                int healthRecovery = (int)(player.MaxHealth * 0.1);
                int manaRecovery = (int)(player.MaxMana * 0.1);
                player.Heal(healthRecovery);
                player.RecoverMana(manaRecovery);
                foreach (var key in knownKeys) Dialogue.RememberEncounter(key);
                int used = potions - player.GetPotionCount("HP") - player.GetPotionCount("MP");
                LastSummary = $"승리 · HP {startingHp} → {player.Health} · 경험치 +{player.Experience - startingXp} · 골드 +{player.Gold - startingGold} · 소모품 {used}개 사용";
                Console.WriteLine(LastSummary);

                monsters.Clear();
                if (!compact) Game.Instance.WaitForKeyPress();
                return true;
            }
            else if (player.Health <= 0)
            {
                // 전투 패배
                Screen.Clear();
                Screen.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("전투에서 패배했습니다...");
                Screen.ResetColor();

                monsters.Clear();
                LastSummary = null;
            }
            return false;
        }

        public bool TryPlayerAction(Monster target, BattleAction action)
        {
            if (!player.IsAlive() || target.Health <= 0 || !Game.Instance.monstersInBattle.Contains(target))
                return false;

            if (action == BattleAction.Attack)
            {
                player.Attack(target);
                return true;
            }

            return action switch
            {
                BattleAction.Skill => player.UseSpecialSkill(target) > 0,
                BattleAction.HealthPotion => player.UsePotion("HP"),
                BattleAction.ManaPotion => player.UsePotion("MP"),
                _ => false
            };
        }

        private TurnResult PlayerTurn(Monster target, EncounterCatalog.Forecast? forecast, bool sheltered, bool canReselect)
        {
            if (forecast != null)
            {
                Console.WriteLine($"다음 행동 · {forecast.Tell}");
                if (sheltered) Console.WriteLine($"준비 효과 · {forecast.Sheltered}");
            }
            while (true)
            {
                Console.WriteLine("1. 공격");
                var skill = player.SpecialSkill;
                Console.WriteLine($"2. 스킬 · {skill.Name} (필요 MP {skill.ManaCost} / 보유 {player.Mana})");
                Console.WriteLine("3. 특수행동");
                if (forecast != null) Console.WriteLine($"4. 현장 대응 · {forecast.Response}");
                if (canReselect) Console.WriteLine("0 / Esc. 대상 다시 선택");
                switch (Screen.ReadChoice(escapeAsBack: canReselect) ?? throw new EndOfStreamException("전투 입력이 종료되었습니다."))
                {
                    case "1":
                        if (TryPlayerAction(target, BattleAction.Attack))
                            return TurnResult.Acted;
                        break;
                    case "2":
                        if (TryPlayerAction(target, BattleAction.Skill))
                            return TurnResult.Acted;
                        break;
                    case "3":
                        if (UseSpecialAction(target))
                            return TurnResult.Acted;
                        break;
                    case "4" when forecast != null:
                        return TurnResult.Responded;
                    case "0" when canReselect:
                        return TurnResult.Reselect;
                    default:
                        Console.WriteLine("잘못된 선택입니다.");
                        break;
                }
            }
        }

        private bool UseSpecialAction(Monster target)
        {
            Console.WriteLine("===== 특수행동 =====");
            Console.WriteLine($"1. 엘릭서 사용 [HP 회복] - 남은 개수: {player.GetPotionCount("HP")}");
            Console.WriteLine($"2. 무미야 사용 [MP 회복] - 남은 개수: {player.GetPotionCount("MP")}");
            Console.WriteLine("0. 돌아가기 (Esc)");
            switch (Screen.ReadChoice(escapeAsBack: true) ?? throw new EndOfStreamException("전투 입력이 종료되었습니다."))
            {
                case "1": return TryPlayerAction(target, BattleAction.HealthPotion);
                case "2": return TryPlayerAction(target, BattleAction.ManaPotion);
                case "0": return false;
                default:
                    Console.WriteLine("잘못된 선택입니다.");
                    return false;
            }
        }

        //적 턴
        private void EnemyTurn(List<Monster> monsters, bool compact)
        {
            Console.WriteLine($"\n적의 턴입니다.");
            foreach (Monster monster in monsters)
            {
                if (!player.IsAlive())
                    break;
                if (monster.Health > 0)
                    monster.EnemyAttack(player);
            }

            if (!compact && player.IsAlive()) Game.Instance.WaitForKeyPress();
        }
    }
}
