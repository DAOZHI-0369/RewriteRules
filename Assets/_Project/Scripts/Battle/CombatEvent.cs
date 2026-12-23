using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 一条已经发生的战斗事实。规则读取事件进行匹配，界面依据同一事件播放表现。
    public sealed class CombatEvent
    {
        // Type 表示事实类型。SkillId 在使用技能和发起攻击时记录技能 ID，其他事件默认留空。
        public readonly string Type, SkillId;
        // Causer 记录造成者，Affected 是匹配第一格的单位。用技能时取使用者，失血时取掉血者。
        public readonly UnitId Causer, Affected;
        // Amount 是事件对应的实际量，Requested 是抵挡前的伤害，Absorbed 是被盾抵消的部分。
        // SourceRule 为来源规则的零基位置，基础事件用 -1，因而所有规则槽均可检查。
        public readonly int Amount, Requested, Absorbed, SourceRule;
        // 结算根编号。一段直击及其产生的规则事件共用编号，下一段另取编号。
        public readonly long RootActionId;

        // 在生成事件时固定双方身份、数量和来源。非伤害事件通常省略 requested 与 absorbed。
        public CombatEvent(string type, UnitId causer, UnitId affected, int amount, long root, int source,
                           string skillId = "", int requested = 0, int absorbed = 0)
        {
            Type = type;
            Causer = causer;
            Affected = affected;
            Amount = amount;
            RootActionId = root;
            SourceRule = source;
            SkillId = skillId;
            Requested = requested;
            Absorbed = absorbed;
        }
    }

    // 事件发生时的数值快照。即使核心已推进到下一回合，界面仍可按原顺序回放。
    public sealed class CombatFrame
    {
        // 产生这帧的事实，决定飘字种类、数值和所属角色。
        public readonly CombatEvent Event;
        // PlayerHP、EnemyHP 保存当时双方生命，PlayerShield、EnemyShield 保存当时双方剩余护盾。
        public readonly int PlayerHP, EnemyHP, PlayerShield, EnemyShield;

        // 从 player 和 enemy 复制数值并关联事件 e，后续单位变化不会改动已记录的帧。
        public CombatFrame(CombatEvent e, CombatUnit player, CombatUnit enemy)
        {
            Event = e;
            PlayerHP = player.HP;
            EnemyHP = enemy.HP;
            PlayerShield = player.Shield;
            EnemyShield = enemy.Shield;
        }
    }

    // 一次 Begin 或成功 TryAct 的输出。一个批次可包含多个独立根行动。
    public sealed class CombatBatch
    {
        // 依记录先后追加的内部快照列表，顺序就是界面的播放顺序。
        readonly List<CombatFrame> frames = new List<CombatFrame>();
        // 对外提供只读帧序列，供播放逻辑和独立测试逐帧检查。
        public IReadOnlyList<CombatFrame> Frames
        {
            get {
                return frames;
            }
        }
        // 该批次全部结算完毕时的战果，可能仍为进行中。
        public CombatOutcome Outcome { get; internal set; }
        // 批次结束时所在的回合。若已完成下一回合的开场规则，这里就是新回合号。
        public int Round { get; internal set; }

        // 将新生成的快照追加到批次末尾，保留同一效果发出的多条事实。
        internal void Add(CombatFrame frame)
        {
            frames.Add(frame);
        }
    }
}
