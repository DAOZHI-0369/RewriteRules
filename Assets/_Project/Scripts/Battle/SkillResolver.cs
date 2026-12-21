namespace RewriteRules.Battle
{
    // 一个技能可以包含多个直击段；每一段结束后才开启下一段。
    internal static class SkillResolver
    {
        // 一次行动只出招一次。每次开始下一段直击前，先结清上一段。
        public static void Resolve(CombatSession session, SkillSpec skill, UnitId actor)
        {
            long root = session.NewRoot();
            session.Record("skill.used", actor, actor, 0, root, -1, skill.id);
            if (skill.attack)
                session.Record("attack.used", actor, actor, 0, root, -1, skill.id);

            bool hasHit = false;
            var context = new EffectContext(session, actor, actor, root, -1);
            foreach (var effect in skill.effects)
            {
                if (session.Handlers.HitEffects.Contains(effect.id))
                {
                    if (hasHit)
                    {
                        session.Chain();
                        if (session.Outcome != CombatOutcome.Playing)
                            return;
                        context = new EffectContext(session, actor, actor, session.NewRoot(), -1);
                    }
                    hasHit = true;
                }

                ApplySkillEffect(context, skill, effect);
                if (session.Outcome != CombatOutcome.Playing)
                    return;
            }
            session.Chain();
        }

        private static void ApplySkillEffect(EffectContext context, SkillSpec skill, EffectSpec effect)
        {
            if (context.Causer == UnitId.Player && skill.attack && effect.id == "damage")
                effect = new EffectSpec(effect.id, effect.target,
                                        effect.amount + StatusResolver.Bonus(context.Session.Player));
            context.Session.Apply(context, effect);
        }
    }
}
