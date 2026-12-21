using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 双方在本场战斗中的身份。Player 指我方，Enemy 指敌方，相对目标在执行效果时再解析。
    public enum UnitId
    {
        Player,
        Enemy
    }

    // 从玩家视角记录战果。Playing 表示继续，Won 表示胜利，Lost 包含生命耗尽和超时。
    public enum CombatOutcome
    {
        Playing,
        Won,
        Lost
    }

    // 输入阶段。Choosing 接受选择，Resolving 正在准备或结算，Finished 永久关闭本场输入。
    public enum CombatPhase
    {
        Choosing,
        Resolving,
        Finished
    }

    // 单个单位的一项状态。核心维护数值，控制器把它复制给界面。
    [Serializable]
    public sealed class StatusState
    {
        // id 标识状态种类，source 记录本次同步的来源，例如行动编号及规则位置。
        public string id, source;
        // stacks 是当前层数，护盾用它表示剩余点数。remainingTurns 是剩余回合数。
        public int stacks, remainingTurns;
    }

    // 保存一方的可变战斗数据。每场为敌我各创建一个实例，所有行动共享本场实例。
    public sealed class CombatUnit
    {
        // 单位身份，创建后固定。事件用它区分造成者和实际受影响者。
        public readonly UnitId Id;
        // 当前生命。效果结算时更新，实际损失和回复均受生命边界限制。
        public int HP { get; internal set; }
        // 生命上限，也是开战时的初始生命值和界面血条的分母。
        public int MaxHP { get; private set; }
        // 可抵消普通伤害的剩余护盾。直接失去生命的效果会跳过它。
        public int Shield { get; internal set; }
        // 本单位的状态列表。列表引用固定，条目随效果和回合清理而更新。
        public readonly List<StatusState> Statuses = new List<StatusState>();

        // 用 id 和正数 maxHP 建立满血单位。无效上限会抛出异常，避免带着错误配置开战。
        public CombatUnit(UnitId id, int maxHP)
        {
            if (maxHP <= 0)
                throw new ArgumentOutOfRangeException("maxHP");
            Id = id;
            HP = MaxHP = maxHP;
        }
    }
}
