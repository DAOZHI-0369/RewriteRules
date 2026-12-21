using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 每场一个实例，持有眩晕抵抗的到期回合和独立的随机源。
    internal sealed class StatusResolver
    {
        private readonly CombatSession _session;

        public StatusResolver(CombatSession session)
        {
            _session = session;
        }

        public static StatusState Find(CombatUnit unit, string id) => unit.Statuses.Find(x => x.id == id);
        public static int Bonus(CombatUnit unit) => Find(unit, "boost")?.stacks ?? 0;

        public static void SetStatus(CombatUnit unit, string id, int stacks, int turns)
        {
            unit.Statuses.RemoveAll(s => s.id == id);
            unit.Statuses.Add(
                new StatusState { id = id, stacks = stacks, remainingTurns = turns, source = "combat" });
        }

        // 仅独立创建会话且未注入判定时使用，正式战斗由 TowerRun 提供。
        Random fallback;
        public Func<double> StunRoll { get; set; }
        readonly Dictionary<UnitId, int> resistanceUntil = new Dictionary<UnitId, int>();

        public void UpdateResistance(CombatUnit unit)
        {
            var status = Find(unit, "resist");
            if (status == null)
                return;
            status.remainingTurns = resistanceUntil[unit.Id] - _session.Turn + 1;
            if (status.remainingTurns <= 0)
                unit.Statuses.Remove(status);
        }

        public bool Skip(CombatUnit unit)
        {
            if (unit.Statuses.RemoveAll(s => s.id == "stun") == 0)
                return false;
            SetStatus(unit, "resist", 1, 2);
            resistanceUntil[unit.Id] = _session.Turn + 2;
            _session.Record("action.skipped", unit.Id, unit.Id, 1, _session.NewRoot(), -1);
            return true;
        }

        public void TickPoison(CombatUnit unit, long root)
        {
            var poison = Find(unit, "poison");
            if (poison == null)
                return;
            var source = unit == _session.Player ? UnitId.Enemy : UnitId.Player;
            _session.Damage(new EffectContext(_session, source, unit.Id, root, -1), unit.Id, poison.stacks);
            _session.CheckDefeat();
            if (--poison.remainingTurns == 0)
                unit.Statuses.Remove(poison);
        }

        public void Apply(string id, EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            switch (id)
            {
            case "poison":
                SetStatus(unit, id, _session.EnemyPower(amount), 2);
                break;
            case "boost":
                SetStatus(unit, id, Bonus(unit) + amount, 0);
                break;
            case "stun":
                if (Find(unit, "resist") != null &&
                    (StunRoll?.Invoke() ?? (fallback ??= new Random()).NextDouble()) < 0.5)
                {
                    _session.Record("stun.resisted", c.Causer, target, 0, c.Root, c.RulePosition);
                    return;
                }
                SetStatus(unit, id, 1, 1);
                break;
            case "cleanse":
                unit.Statuses.RemoveAll(s => s.id == "poison" || s.id == "stun");
                break;
            }
            _session.Record(id, c.Causer, target, amount, c.Root, c.RulePosition);
        }
    }
}
