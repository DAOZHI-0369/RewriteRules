using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    // 每个特效预制件绑定一个不循环的 Play 状态，帧序和节奏直接在 Animation 窗口编辑。
    [RequireComponent(typeof(Image),typeof(Animator))]
    public sealed class BattleEffect : MonoBehaviour
    {
        // 使用完整状态路径，避免依赖具体的特效文件名。
        static readonly int PlayState=Animator.StringToHash("Base Layer.Play");
        // 场景实例默认隐藏，第一次激活时才缓存 Animator。
        Animator animator;
        // 结算页通过此属性等待特效自然结束。
        public bool Playing => gameObject.activeInHierarchy;

        // 仅运行时初始化，编辑预制件时可以自由拖动时间轴。
        void Awake() { animator=GetComponent<Animator>(); }

        // 激活后从片段首帧开始。同一实例连续触发时也会重置播放位置。
        public void Play()
        {
            gameObject.SetActive(true);
            if(!animator||!animator.isActiveAndEnabled||!animator.runtimeAnimatorController)
            {
                Stop();
                return;
            }
            animator.Play(PlayState,0,0);
            animator.Update(0);
        }

        // 读取 Animator 的实际进度，调整关键帧或片段长度后无需同步另一份计时表。
        void LateUpdate()
        {
            if(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f) Stop();
        }

        // 复用同一实例，跳过表现时立即从舞台隐藏。
        public void Stop() { gameObject.SetActive(false); }
    }
}
