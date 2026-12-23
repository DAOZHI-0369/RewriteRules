using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 向效果处理器传递本次执行所需的战斗实例、身份和来源信息。
    public sealed class EffectContext
    {
        // 当前会话。处理器通过它修改实际单位并记录变化。
        public readonly CombatSession Session;
        // Causer 沿用命中事件的造成者，Trigger 取该事件的实际受影响者，后者用于解析相对目标。
        public readonly UnitId Causer, Trigger;
        // 当前根行动编号，连锁产生的所有事实沿用此编号。
        public readonly long Root;
        // 正在执行的规则位置，从 0 开始。直接执行技能本体时为 -1。
        public readonly int RulePosition;

        // 绑定本次效果的执行上下文。基础技能把使用者同时作为 causer 和 trigger。
        internal EffectContext(CombatSession session, UnitId causer, UnitId trigger, long root, int position)
        {
            Session = session;
            Causer = causer;
            Trigger = trigger;
            Root = root;
            RulePosition = position;
        }
    }

    // 按稳定 ID 注册条件、对象和结果。新行为在对应字典中扩展，已有行为通过配置复用。
    public sealed class CombatHandlers
    {
        // 条件 ID 对应一个判断函数，输入候选事件和规则，返回该事件是否符合条件。
        public readonly Dictionary<string, Func<CombatEvent, RuleSpec, bool>> Conditions =
            new Dictionary<string, Func<CombatEvent, RuleSpec, bool>>();
        // 第三格对象 ID 对应一个选择函数，输入实际触发单位，返回效果最终施加的单位。
        public readonly Dictionary<string, Func<UnitId, UnitId>> Objects =
            new Dictionary<string, Func<UnitId, UnitId>>();
        // 结果 ID 对应执行函数，依次接收上下文、解析后的目标和配置量。
        public readonly Dictionary<string, Action<EffectContext, UnitId, int>> Effects =
            new Dictionary<string, Action<EffectContext, UnitId, int>>();
        // 自定义直击效果注册到这里；规则追加的伤害不会另开一段。
        public readonly HashSet<string> HitEffects = new HashSet<string> { "damage", "strike", "drain" };
        // 第一格独立使用单位判断函数，内置仅允许我方或敌方，避免误用第三格的相对选择器。
        public readonly Dictionary<string, Func<UnitId, bool>> TriggerObjects =
            new Dictionary<string, Func<UnitId, bool>>();

        // 注册内置选择器、事件条件和原子效果。可在构造会话前向此实例添加自定义处理器。
        public CombatHandlers()
        {
            TriggerObjects.Add("either", u => true);
            Conditions.Add("hurt", (e, r) => e.Type == "damage.resolved" && e.Amount > 0);
            Conditions.Add("changed", (e, r) => e.Type == "life.lost" || e.Type == "life.restored");
            Conditions.Add("basic", (e, r) => e.Type == "attack.used" &&
                                              (e.SkillId == "attack.basic" || e.SkillId == "enemy.basic"));
            Effects.Add("strike", (c, u, n) => c.Session.Health.Strike(c, u, n, drain: false));
            Effects.Add("drain", (c, u, n) => c.Session.Health.Strike(c, u, n, drain: true));
            foreach (var id in new[] { "stun", "cleanse", "dispel", "boost", "poison"})
            {
                string key = id;
                Effects.Add(key, (c, u, n) => c.Session.Statuses.Apply(key, c, u, n));
            }
            TriggerObjects.Add("player", u => u == UnitId.Player);
            TriggerObjects.Add("enemy", u => u == UnitId.Enemy);
            Objects.Add("player", u => UnitId.Player);
            Objects.Add("enemy", u => UnitId.Enemy);
            // 例如敌方失血时，trigger 指敌方，opponent 指我方，无论伤害由谁造成。
            Objects.Add("trigger", u => u);
            Objects.Add("opponent", u => u == UnitId.Player ? UnitId.Enemy : UnitId.Player);
            // 每种条件先核对事件类型，再按需检查技能 ID。空筛选允许该类型的所有技能。
            foreach (var type in new[] { "skill.used", "attack.used", "turn.started", "life.lost",
                                         "life.restored", "shield.gained", "shield.depleted",
                                         "damage.resolved" })
            {
                var eventType = type;
                Conditions.Add(eventType, (e, r) => e.Type == eventType && (string.IsNullOrEmpty(r.skillId) ||
                                                                            r.skillId == e.SkillId));
            }
            Effects.Add("damage", (c, u, n) => c.Session.Damage(c, u, n));
            Effects.Add("life.lose", (c, u, n) => c.Session.LoseLife(c, u, n));
            Effects.Add("life.restore", (c, u, n) => c.Session.RestoreLife(c, u, n));
            Effects.Add("shield.add", (c, u, n) => c.Session.AddShield(c, u, n));
            Effects.Add("prepare.recover", (c, u, n) => c.Session.RecoverMissing(c, u, n));
            Effects.Add("prepare.guard", (c, u, n) => c.Session.Guard(c, u, n));
        }
    }
}
