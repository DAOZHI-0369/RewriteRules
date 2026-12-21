using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 规则只看本段事件。事件按时间追加，装备顺序决定哪些事件可见。
    internal static class RuleResolver
    {
        public static void Resolve(CombatSession session, IReadOnlyList<RuleSpec> rules,
                                   IReadOnlyList<CombatEvent> events, CombatBatch batch)
        {
            for (int slot = 0; slot < rules.Count && session.Outcome == CombatOutcome.Playing; slot++)
            {
                var rule = rules[slot];
                if (!rule.enabled)
                    continue;
                var match = FirstMatch(session.Handlers, rule, events, slot);
                if (match == null)
                    continue;

                int before = events.Count;
                var context =
                    new EffectContext(session, match.Causer, match.Affected, match.RootActionId, slot);
                session.Apply(context, rule.effect);
                // 满血治疗等没有数值变化的效果只点亮槽位，不产生可再次触发的事件。
                if (events.Count == before)
                {
                    var marker = new CombatEvent("rule.executed", match.Causer, match.Affected, 0,
                                                 match.RootActionId, slot);
                    batch.Add(new CombatFrame(marker, session.Player, session.Enemy));
                }
            }
        }

        private static CombatEvent FirstMatch(CombatHandlers handlers, RuleSpec rule,
                                              IReadOnlyList<CombatEvent> events, int slot)
        {
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.SourceRule >= slot)
                    continue;
                if (handlers.TriggerObjects[rule.triggerObject](e.Affected) &&
                    handlers.Conditions[rule.condition](e, rule))
                    return e;
            }
            return null;
        }
    }
}
