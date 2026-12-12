using UnityEngine;
using UnityEngine.SceneManagement;
using RewriteRules.Battle;

namespace RewriteRules.Workshop
{
    // Existing stamp completion emits the recipe; no change to assembly or stamp timing.
    // 监听铸字间盖章完成事件，将已确认的四段配方送入战斗场景。
    public sealed class WorkshopBattleEntry:MonoBehaviour
    {
        // 场景中持有确认结果的铸字间组件，订阅与解除订阅都通过此引用完成。
        public WorkshopScene workshop;
        // 当前入口是否已开始加载战斗。置位后忽略重复确认，随本场景实例销毁。
        bool entering;
        // 在铸字间开始交互前注册入口，等原有盖章流程完成后再接收配方。
        void Awake() { workshop.onRecipeAccepted.AddListener(EnterBattle); }
        // 随场景销毁时解除事件订阅。若铸字间组件已经销毁则跳过。
        void OnDestroy() { if(workshop) workshop.onRecipeAccepted.RemoveListener(EnterBattle); }
        // 接收盖章确认的 recipe，先锁定入口并保存配方，再请求加载 BattleA。
        public void EnterBattle(Recipe recipe)
        {
            if(entering) return;
            entering=true;
            // 场景切换将销毁当前组件，须提前把配方交给跨场景存储，供战斗控制器启动时领取。
            BattleHandoff.Set(recipe,workshop.view.GetComponent<FourTypeAssembler>().Stock);
            // TODO: transition presentation. Direct entry keeps the authored scenes intact.
            SceneManager.LoadScene("BattleA");
        }
    }
}
