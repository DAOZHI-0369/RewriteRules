using System;
using System.Collections.Generic;
using UnityEngine;

namespace RewriteRules.Battle
{
    // 在 Resources/TowerBalance 编辑。每一行同时保存数值和表现，行序就是楼层顺序。
    public sealed class TowerBalance : ScriptableObject
    {
        [Min(1)] public int playerHP = 42;
        [Min(1)] public int turnLimit = 15;
        public List<SkillSpec> skills;
        public List<string> actionSlots;
        public Floor[] floors;

        [Serializable]
        public sealed class Floor
        {
            public string name;
            [Min(1)] public int hp, attack;
            [Tooltip("每隔指定回合数释放一次技能，其余回合普攻，首次释放在第N回合")]
            [Min(1)] public int interval = 1;
            public SkillSpec opening;
            public RuntimeAnimatorController animator;
            [Min(0)] public float contactSeconds;

            public void Configure(CombatConfig config)
            {
                config.enemyHP = hp;
                config.enemyAttack = attack;
                config.enemyPattern.Clear();
                for (int i = 1; i < interval; i++)
                {
                    var basic = new SkillSpec { id = "enemy.basic", title = "普攻", attack = true };
                    basic.effects.Add(new EffectSpec("strike", "player", 100));
                    config.enemyPattern.Add(basic);
                }
                config.enemyPattern.Add(CopySkill(opening));
            }
        }

        // 战斗会改变可用性和槽位。只把副本交给纯 C# 结算层。
        public CombatConfig CreateConfig(Floor floor)
        {
            var config = new CombatConfig
            {
                playerHP = playerHP,
                roundLimit = turnLimit,
                skills = skills.ConvertAll(CopySkill),
                actionSlots = new List<string>(actionSlots)
            };
            floor.Configure(config);
            return config;
        }

        static SkillSpec CopySkill(SkillSpec source)
        {
            return new SkillSpec
            {
                id = source.id, title = source.title, attack = source.attack, available = source.available,
                effects = source.effects.ConvertAll(e => new EffectSpec(e.id, e.target, e.amount))
            };
        }
    }
}
