using System;

namespace RewriteRules.Battle
{
    // 负责生命与护盾变化。所有变化都通过会话写入事件，胜负由调用方在效果边界检查。
    internal sealed class DamageResolver
    {
        private readonly CombatSession _session;

        public DamageResolver(CombatSession session)
        {
            _session = session;
        }

        public void Strike(EffectContext context, UnitId target, int percent, bool drain)
        {
            var unit = _session.Unit(target);
            int before = unit.HP;
            Damage(context, target, _session.EnemyPower(percent));
            if (drain && unit.HP > 0)
                RestoreLife(context, context.Causer, (before - unit.HP) / 2);
        }

        // 结算一次普通伤害。先减伤再扣护盾，再按剩余生命截断实伤。上下文 c 提供造成者和事件来源。
        public void Damage(EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            int oldShield = unit.Shield;
            int requested = amount;
            var guard = StatusResolver.Find(unit, "prepare.guard");
            if (guard != null)
                amount -= amount * guard.stacks / 100;
            int absorbed = Math.Min(unit.Shield, amount);
            unit.Shield -= absorbed;
            int lost = Math.Min(unit.HP, amount - absorbed);
            unit.HP -= lost;
            SyncShield(unit, "action." + c.Root);
            // 例如 5 点伤害命中 3 点盾，伤害事件保留请求量 5 和吸收量 3，失血事件只记录实际掉血 2。
            _session.Record("damage.resolved", c.Causer, target, lost, c.Root, c.RulePosition, "", requested,
                            absorbed);
            // 仅当本次命中使正数护盾降至零时记录耗尽。完全抵挡时不会产生失血事件。
            if (oldShield > 0 && unit.Shield == 0)
                _session.Record("shield.depleted", c.Causer, target, oldShield, c.Root, c.RulePosition);
            if (lost > 0)
                _session.Record("life.lost", c.Causer, target, lost, c.Root, c.RulePosition);
        }

        // 直接扣除目标生命，绕过护盾。实际损失至多为当前生命，零变化不发事件。
        public void LoseLife(EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            int lost = Math.Min(unit.HP, amount);
            unit.HP -= lost;
            if (lost > 0)
                _session.Record("life.lost", c.Causer, target, lost, c.Root, c.RulePosition);
        }

        // 向目标回复至多 amount 点生命，以缺失生命为上限。满血时不产生回复事件。
        public void RestoreLife(EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            if (StatusResolver.Find(unit, "poison") != null)
                amount = amount * 70 / 100;
            int gained = Math.Min(unit.MaxHP - unit.HP, amount);
            unit.HP += gained;
            if (gained > 0)
                _session.Record("life.restored", c.Causer, target, gained, c.Root, c.RulePosition);
        }

        // 将 amount 叠加到目标现有护盾并同步状态，正数增量才产生获得护盾事件。
        public void AddShield(EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            unit.Shield += amount;
            SyncShield(unit, "action." + c.Root + "/rule." + c.RulePosition);
            if (amount > 0)
                _session.Record("shield.gained", c.Causer, target, amount, c.Root, c.RulePosition);
        }

        // 用当前盾量重建该单位的护盾状态，保留其他状态。source 标记最近一次同步来源，盾归零时移除条目。
        public static void SyncShield(CombatUnit unit, string source)
        {
            unit.Statuses.RemoveAll(s => s.id == "shield");
            if (unit.Shield > 0)
                unit.Statuses.Add(new StatusState { id = "shield", source = source, stacks = unit.Shield,
                                                    remainingTurns = 1 });
        }
    }
}
