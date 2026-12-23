using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 一个原子效果的配置。技能可按顺序包含多个效果，每条规则持有一个结果。
    [Serializable]
    public sealed class EffectSpec
    {
        // id 选择执行函数，target 选择受益或受损单位。两者分别在 Effects 和 Objects 中查找。
        public string id, target;
        // 非负效果量。增减方向由效果种类决定，最终变化量还会受护盾和生命上限影响。
        public int amount;

        // 允许先创建空配置，再逐项填写。会话初始化时统一校验效果。
        public EffectSpec()
        {
        }

        // 按效果 ID、目标选择器 ID、数值构造一项配置，供规则转换或测试使用。
        public EffectSpec(string id, string target, int amount)
        {
            this.id = id;
            this.target = target;
            this.amount = amount;
        }
    }

    // 描述一招的标识、界面信息及执行顺序。玩家技能和敌人排程使用同一结构。
    [Serializable]
    public sealed class SkillSpec
    {
        // id 用于行动绑定及规则筛选，title 是可替换的显示名称。
        public string id, title;
        // attack 决定是否额外记录发起攻击事件。available 决定玩家能否选用此技能。
        public bool attack, available = true;
        // 按顺序执行。直击之间结算规则，治疗、加盾等附加效果留在当前段。
        public List<EffectSpec> effects = new List<EffectSpec>();
    }

    // 一条四段规则。列表中的位置决定它能接收哪些上游事件。
    [Serializable]
    public sealed class RuleSpec
    {
        // First object is absolute. Relative selectors are legal only in effect.target.
        // triggerObject 筛选实际触发单位，condition 匹配事件，skillId 可限定具体技能，留空则不限。
        public string triggerObject, condition, skillId;
        // 关闭时跳过本槽并保留其位置，后续槽仍按原顺序检查。
        public bool enabled = true;
        // effect.target 对应第三格的效果对象，effect.id 和 amount 共同描述第四格的结果。
        public EffectSpec effect;
    }

    // 一场战斗的参数。控制器按场复制，避免运行中的换技影响下一场。
    [Serializable]
    public sealed class CombatConfig
    {
        // playerHP 和 enemyHP 分别为双方初始生命上限。turnLimit 是允许完成的最后一个回合。
        public int enemyAttack;
        public int playerHP = 42, enemyHP = 18, roundLimit = 15;
        // 玩家技能库，含可供换入的技能。每个技能 ID 必须唯一。
        public List<SkillSpec> skills = new List<SkillSpec>();
        // 敌方按回合循环使用的招式列表。首回合取第一项，至少需要一项。
        public List<SkillSpec> enemyPattern = new List<SkillSpec>();
        // 固定行动键按顺序绑定的技能 ID。多个键可共享同一技能，槽位数量与规则数量独立。
        public List<string> actionSlots = new List<string>();
    }
}
