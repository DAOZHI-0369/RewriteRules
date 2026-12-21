using UnityEngine;
using RewriteRules.Battle;

namespace RewriteRules.BattleUI
{
    // 按稳定技能 ID 绑定场景中的特效实例。不同技能可复用预制件并独立调整位置与缩放。
    [System.Serializable]
    public sealed class AttackVisual
    {
        // 对应 SkillSpec.id，与行动键位置、按钮文案无关。
        public string skillId;
        // 在角色命中帧播放。一次出招只有一次攻击表现，多段实伤分别由血量界面处理。
        public BattleEffect effect;
    }

    // 将结算队列中的事实映射到舞台表现，不读取技能伤害配置，也不修改战斗状态。
    public sealed class BattleEffects : MonoBehaviour
    {
        // 玩家和敌方的攻击映射，敌方两种排程可共享同一推车纸尘实例。
        public AttackVisual[] attacks;
        // 双方各自的加盾、回复位置，按实际受影响的单位选择。
        public BattleEffect playerGuard, enemyGuard, playerHeal, enemyHeal;
        // 规则星光覆盖在真正触发的编号圆点上，跟随列表滚动。
        public BattleEffect ruleSpark;
        // 缓存所有场景实例，包括尚未激活的预制件，便于换场和跳过时统一清理。
        BattleEffect[] instances;
        RectTransform litDot;
        RectTransform viewport;

        // 开战前收集本层特效，预制件单独查看时仍可以看到预览帧。
        void Awake()
        {
            instances=GetComponentsInChildren<BattleEffect>(true);
            Clear();
        }

        // 战斗结束时等待已启动的特效自然播完，避免结算遮住最后一次规则反馈。
        public bool Playing
        {
            get
            {
                foreach(var fx in instances) if(fx.Playing) return true;
                return false;
            }
        }

        // 只处理已经执行的游戏事件。首次命中规则时由控制器传入对应行，后续事实不重复闪光。
        public void Present(CombatEvent e,bool firstRuleFrame,BattleRulesView rules)
        {
            if(firstRuleFrame)
            {
                viewport=rules.listScroll.viewport;
                if(e.SourceRule<rules.listScroll.content.childCount)
                {
                    var row=rules.listScroll.content.GetChild(e.SourceRule);
                    litDot=row.Find("Dot") as RectTransform;
                    if(PlaceSpark()) ruleSpark.Play();
                }
            }
            bool player=e.Affected==UnitId.Player;
            switch(e.Type)
            {
                case "attack.used":
                    foreach(var binding in attacks)
                        if(binding.skillId==e.SkillId&&binding.effect) { binding.effect.Play(); break; }
                    break;
                case "guard.gained":
                case "shield.gained":
                    (player?playerGuard:enemyGuard).Play();
                    break;
                case "life.restored":
                    (player?playerHeal:enemyHeal).Play();
                    break;
            }
        }

        // 用世界坐标在相同 Canvas 的两个图层间对齐。滚出可见区域的行不在面板外闪烁。
        bool PlaceSpark()
        {
            if(!litDot||!litDot.gameObject.activeInHierarchy) return false;
            var point=litDot.TransformPoint(litDot.rect.center);
            if(!viewport.rect.Contains(viewport.InverseTransformPoint(point))) return false;
            ruleSpark.transform.position=point;
            return true;
        }

        // 滚动中同步位置，规则选中和高亮底色仍由规则面板独立维护。
        void LateUpdate()
        {
            if(ruleSpark.Playing&&!PlaceSpark()) ruleSpark.Stop();
        }

        // 统一回收尚未结束的表现，同时解除对上一局编号的引用。
        public void Clear()
        {
            foreach(var fx in instances) fx.Stop();
            litDot=viewport=null;
        }
    }
}
