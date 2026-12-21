using RewriteRules.Workshop;

namespace RewriteRules.Battle
{
    // 将铸字间四槽配方翻译为核心能执行的规则，不读写本局进度。
    public static class RuleCompiler
    {
        public static RuleSpec Compile(Recipe recipe)
        {
            var table = PieceCatalog.Current;
            var condition = table.Get(recipe.trigger);
            var result = table.Get(recipe.effect);
            return new RuleSpec
            {
                triggerObject = table.Get(recipe.actor).handler,
                condition = condition.handler,
                skillId = string.IsNullOrEmpty(condition.skillId) ? null : condition.skillId,
                effect = new EffectSpec(result.handler, table.Get(recipe.target).handler, result.amount)
            };
        }
    }
}
