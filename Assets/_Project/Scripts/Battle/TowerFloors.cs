using System;
using UnityEngine;

namespace RewriteRules.Battle
{
    // 铸字间、战斗场景和测试共用这一份楼层表。楼层编号从 1 开始。
    public static class TowerFloors
    {
        static TowerBalance balance;
        public static TowerBalance Balance
        {
            get
            {
                if (!balance) balance = Resources.Load<TowerBalance>("TowerBalance");
                if (!balance || balance.floors == null || balance.floors.Length == 0)
                    throw new InvalidOperationException("Resources/TowerBalance 缺失或未配置楼层");
                return balance;
            }
        }

        public static int Count => Balance.floors.Length;
        public static string NameAt(int floor) => Get(floor).name;
        public static void Configure(CombatConfig config, int floor) => Get(floor).Configure(config);

        public static TowerBalance.Floor Get(int floor)
        {
            if (floor < 1 || floor > Count) throw new ArgumentOutOfRangeException(nameof(floor));
            var row = Balance.floors[floor - 1];
            if (row == null || string.IsNullOrWhiteSpace(row.name) || row.hp < 1 || row.attack < 1 ||
                row.interval < 1 || row.opening == null || !row.animator || row.contactSeconds < 0)
                throw new InvalidOperationException($"请检查 TowerBalance 第 {floor} 层的数值、招式和动画");
            return row;
        }
    }
}