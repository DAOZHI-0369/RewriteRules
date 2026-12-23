using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 每场战斗创建一个状态结算器，负责状态创建、叠加、执行和到期管理。
    internal sealed class StatusResolver
    {
        private readonly CombatSession _session;
        private int _nextInstanceId = 1;
        private readonly Func<string, StatusDefinition> _getStatusDefinition;
        private readonly Dictionary<string, Action<CombatUnit, StatusState>> _turnStartHandlers = new();
        private bool _skipCurrentAction;
        public StatusResolver(CombatSession session, Func<string, StatusDefinition> getStatusDefinition)
        {
            _session = session;
            _getStatusDefinition = getStatusDefinition;

            _turnStartHandlers.Add("poison", ResolvePoison);
            _turnStartHandlers.Add("stun", ResolveStun);
            
        }

        public static StatusState Find(CombatUnit unit, string id) => unit.Statuses.Find(x => x.statusId == id);
        public static int Bonus(CombatUnit unit) => Find(unit, "boost")?.amount ?? 0;

        public void SetStatus(CombatUnit targetUnit, string statusId, int amount, int remainingTurns, UnitId sourceUnitId, string sourceId)
        {
            StatusDefinition definition = _getStatusDefinition(statusId);
            StatusState existingStatus = Find(targetUnit, statusId);

            if (existingStatus != null)
            {
                switch (definition.stackMode)
                {
                    case StackMode.Independent: 
                        break;
                    case StackMode.Refresh:
                        existingStatus.remainingTurns = remainingTurns;
                        return;
                    case StackMode.AddValue:
                        existingStatus.amount += amount;
                        return;
                    case StackMode.AddDuration:
                        if(existingStatus.IsPermanent || remainingTurns == StatusState.Permanent)
                        {
                            existingStatus.remainingTurns = StatusState.Permanent;
                        }
                        else
                        {
                            existingStatus.remainingTurns += remainingTurns;
                        }
                        return;
                    case StackMode.Replace:
                        targetUnit.Statuses.Remove(existingStatus);
                        break;
                    case StackMode.Ignore:
                        return;
                }
            }
            StatusState newStatus = CreateStatus
            (
                statusId,
                amount,
                remainingTurns,
                sourceUnitId,
                sourceId
            );
            targetUnit.Statuses.Add(newStatus);
        }

        // 仅独立创建会话且未注入判定时使用，正式战斗由 TowerRun 提供。
        Random fallback;
        public Func<double> StunRoll { get; set; }

        public void Apply(string id, EffectContext c, UnitId target, int amount)
        {
            var unit = _session.Unit(target);
            switch (id)
            {
            case "poison":
                SetStatus(unit, id, _session.EnemyPower(amount), 2, c.Causer, $"action.{c.Root}/rule.{c.RulePosition}");
                break;
            case "boost":
                SetStatus(unit, id, amount, StatusState.Permanent, c.Causer, $"action.{c.Root}/rule.{c.RulePosition}");
                break;
            case "stun":
                if (Find(unit, "resist") != null &&
                    (StunRoll?.Invoke() ?? (fallback ??= new Random()).NextDouble()) < 0.5)
                {
                    _session.Record("stun.resisted", c.Causer, target, 0, c.Root, c.RulePosition);
                    return;
                }
                SetStatus(unit, id, 1, 1, c.Causer, $"action.{c.Root}/rule.{c.RulePosition}");
                break;
            case "cleanse":
                //移除目标身上所有允许净化的负面效果
                amount = RemoveStatusesByType(unit, StatusType.Debuff);
                break;
            case "dispel":
                //移除目标身上所有允许驱散的增益效果
                amount = RemoveStatusesByType(unit, StatusType.Buff);
                break;
            }
            _session.Record(id, c.Causer, target, amount, c.Root, c.RulePosition);
        }

        public bool ResolveTurnStartStatuses(CombatUnit unit)
        {
            _skipCurrentAction = false; //重置跳过标记

            var snapshot = unit.Statuses.ToArray(); //创建状态快照

            foreach (var status in snapshot)
            {
                if(_session.Outcome != CombatOutcome.Playing) //战斗已结束
                    break;
                if(!unit.Statuses.Contains(status)) 
                    continue; // 可能被其他状态清除

                //查询当前状态是否存在回合开始触发器
                if(_turnStartHandlers.TryGetValue(status.statusId, out var handler))
                {
                    handler(unit, status); //执行当前状态的主动效果
                }

                if(status.statusId == "prepare.guard") continue;

                if (unit.Statuses.Contains(status))
                {
                    ReduceDuration(unit, status);
                }
            }
            //如果当前回合跳过，则赋予眩晕抗性
            if(_skipCurrentAction && _session.Outcome == CombatOutcome.Playing)
            {
                GrantStunResistance(unit);
                //记录跳过事件
                _session.Record("action.skipped", unit.Id, unit.Id, 1, _session.NewRoot(), -1);
            }
            return _skipCurrentAction;
        }

        private int NextInstanceId() => _nextInstanceId++;

        private StatusState CreateStatus(string statusId, int amount, int remainingTurns, UnitId sourceUnitId, string sourceId)
        {
            return new StatusState
            {
                statusId = statusId,
                amount = amount,
                remainingTurns = remainingTurns,
                sourceId = sourceId,
                sourceUnitId = sourceUnitId,
                instanceId = NextInstanceId()
            };
        }

        private void ReduceDuration(CombatUnit unit, StatusState status)
        {
            if(status.IsPermanent) return;
            status.remainingTurns--;
            if(status.remainingTurns <= 0)
            {
                unit.Statuses.Remove(status);
            }
        }
        private void GrantStunResistance(CombatUnit unit)
        {
            SetStatus(unit, "resist", 1, 2, unit.Id, "stun.end");
        }

        //移除目标身上指定类别且允许驱散的状态:被移除的状态目标unit，需要移除的状态类别type
        private int RemoveStatusesByType(CombatUnit unit, StatusType type)
        {
            return unit.Statuses.RemoveAll(s =>
            {
                //根据状态实例的id查询公共配置
                StatusDefinition definition = _getStatusDefinition(s.statusId);
                //同时满足:类别 和 允许移除
                return definition.statusType == type && definition.canDispel;
            });
        }
        private void ResolvePoison(CombatUnit unit, StatusState status)
        {
            long root = _session.NewRoot();
            var context = new EffectContext(_session, status.sourceUnitId, unit.Id, root, -1);

            _session.Damage(context, unit.Id, status.amount);

            _session.CheckDefeat();

            if (_session.Outcome == CombatOutcome.Playing)
            {
                _session.Chain();
            }
        }

        private void ResolveStun(CombatUnit unit, StatusState status)
        {
            _skipCurrentAction = true;
        }
    }
}
