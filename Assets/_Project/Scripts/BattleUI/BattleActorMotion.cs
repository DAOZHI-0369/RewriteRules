using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    // 角色的 Image 由原生 Animator 驱动。编辑模式和战斗共用同一组精灵关键帧。
    [RequireComponent(typeof(Image),typeof(Animator))]
    public sealed class BattleActorMotion : MonoBehaviour
    {
        // 控制器的状态和触发参数。换角色时可替换片段，保留这三个名称。
        static readonly int Idle=Animator.StringToHash("Base Layer.Idle");
        static readonly int Attack=Animator.StringToHash("Base Layer.Attack");
        static readonly int StrikeTrigger=Animator.StringToHash("Strike");

        // 从攻击片段起点到命中帧的秒数。只影响飘字、特效与动作对齐，不参与伤害计算。
        [Min(0)] public float contactSeconds;
        // 缓存本角色的动画组件。原生控制器负责待机循环和攻击结束后的自动回位。
        Animator animator;

        // 是否还有攻击尚未播完。禁用角色时不能阻塞整场战斗。
        public bool Attacking => isActiveAndEnabled && animator && animator.isActiveAndEnabled &&
            animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Attack;

        // 按片段实际播放进度判断接触时刻，调节状态速度后仍与动作同步。
        public bool BeforeContact
        {
            get
            {
                if(!Attacking) return false;
                var state=animator.GetCurrentAnimatorStateInfo(0);
                return state.normalizedTime*state.length<contactSeconds;
            }
        }

        // 初始化运行时引用，编辑器预览不执行战斗逻辑。
        void Awake() { animator=GetComponent<Animator>(); }

        // 开战或跳过时撤销未消费的指令，并立即采样待机第一帧。
        public void ResetPose()
        {
            if(!animator||!animator.isActiveAndEnabled) return;
            animator.ResetTrigger(StrikeTrigger);
            animator.Play(Idle,0,0);
            animator.Update(0);
        }

        // 战斗协程可能在 Animator 本帧求值之后出招，直接进入 Attack 并立即采样首帧。
        // 控制器的 Strike 触发器仍可用于 Animator 窗口手动试播，收招统一走退出过渡。
        public void Strike()
        {
            if(!isActiveAndEnabled||!animator.isActiveAndEnabled||!animator.runtimeAnimatorController) return;
            animator.ResetTrigger(StrikeTrigger);
            animator.Play(Attack,0,0);
            animator.Update(0);
        }

    }
}
