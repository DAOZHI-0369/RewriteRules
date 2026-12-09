using System;
using System.Collections.Generic;

namespace RewriteRules.Prototype
{
    public enum Move { Heavy, Combo, Guard }
    public enum RuleTarget { None, Enemy, Self }
    public enum BattleResult { Playing, Won, Lost }

    // R03 floor 1 parity; optional test rule is off after every restart.
    public sealed class BattleCore
    {
        public const int PlayerMax = 42, EnemyMax = 18, TurnLimit = 15;
        static readonly int[][] Pattern = { new[] { 5 }, new[] { 3, 3 } };
        public int HP { get; private set; } = PlayerMax;
        public int EnemyHP { get; private set; } = EnemyMax;
        public int Turn { get; private set; } = 1;
        public BattleResult Result { get; private set; }
        public RuleTarget Target { get; private set; }
        public string Log { get; private set; } = "战斗开始。先看敌方预告，再选一招。";
        public string Intent => Turn % 2 == 1 ? "5" : "3 + 3";

        public void SetTarget(RuleTarget target)
        {
            if (Turn == 1 && HP == PlayerMax && EnemyHP == EnemyMax && Result == BattleResult.Playing)
                Target = target;
        }
        public void Act(Move move)
        {
            if (Result != BattleResult.Playing) return;
            int block;
            switch (move)
            {
                case Move.Heavy: block = 0; break;
                case Move.Combo: block = 0; break;
                case Move.Guard: block = 9; break;
                default: return;
            }
            var lines = new List<string>();
            if (move == Move.Guard) lines.Add("架势：获得 9 格挡。");
            int before = EnemyHP;
            int count = move == Move.Combo ? 3 : 1;
            int power = move == Move.Heavy ? 9 : 3;
            for (int i = 0; i < count && EnemyHP > 0; i++) EnemyHP = Math.Max(0, EnemyHP - power);
            lines.Add("你造成 " + (before - EnemyHP) + " 点伤害。");
            if (EnemyHP > 0 && move == Move.Guard && Target != RuleTarget.None)
            {
                if (Target == RuleTarget.Enemy) EnemyHP = Math.Max(0, EnemyHP - 4);
                else HP = Math.Max(0, HP - 4);
                lines.Add("规则生效：" + (Target == RuleTarget.Enemy ? "敌人" : "你") + "失去 4 生命。");
            }
            if (HP > 0 && EnemyHP > 0)
            {
                before = HP;
                foreach (int hit in Pattern[(Turn - 1) % 2])
                {
                    if (HP == 0) break;
                    int blocked = Math.Min(block, hit);
                    block -= blocked;
                    HP = Math.Max(0, HP - hit + blocked);
                }
                lines.Add("运字工造成 " + (before - HP) + " 点实伤。");
            }
            if (HP == 0) Result = BattleResult.Lost;
            else if (EnemyHP == 0) Result = BattleResult.Won;
            else if (Turn == TurnLimit) { Result = BattleResult.Lost; lines.Add("十五回合超时。"); }
            else Turn++;
            if (Result == BattleResult.Won) lines.Add("通关：印章盖在正确的一面。");
            if (Result == BattleResult.Lost) lines.Add("失败：本次印刷未通过。");
            Log = string.Join("\n", lines);
        }
    }
}
