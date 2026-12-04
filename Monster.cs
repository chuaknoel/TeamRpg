using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeamRpg
{
    public class Monster
    {
        public string Name;

        public int Health;
        public int Mana;
        public int Attack;
        public int Defense;
        public int RewardGold;


        // 생성자
        public Monster(string name, int health, int mana, int attack, int defense, int rewardGold)
        {
            Name = name;
            Health = health;
            Mana = mana;
            Attack = attack;
            Defense = defense;
            RewardGold = rewardGold;
        }

        //적의 능력치 출력
        //public void PrintInfo(int number)
        //{
        //    Console.WriteLine($"{number}. {Name} (체력: {Health}, 마나: {Mana}, 공격력: {Attack}, 방어력: {Defense})");
        //}
        //공격을 받을 때
        public void TakeDamage(int damage)
        {
            Health -= damage;
            if (Health < 0) Health = 0;
        }
        //공격할 때
        public void EnemyAttack(Player player, Random? random = null)
        {
            if (Health <= 0 || !player.IsAlive())
                return;

            double roll = (random ?? Random.Shared).NextDouble();
            int attackPower = (int)(Attack * (0.9 + roll * 0.2));
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"\n{Name}");
            Console.ResetColor();
            Console.WriteLine($"이(가) {player.Name}을(를) 공격합니다!");
            player.TakeDamage(attackPower);
        }
    }
}
