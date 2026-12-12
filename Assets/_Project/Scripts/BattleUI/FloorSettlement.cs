using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using RewriteRules.Workshop;
using RewriteRules.Battle;

namespace RewriteRules.BattleUI
{
    // 首层验版单。战果由核心提交，动画只决定何时允许点击出口。
    public sealed class FloorSettlement : MonoBehaviour
    {
        // 覆盖在战斗舞台上的独立图层，背景固定，仅纸面和章柄移动。
        public GameObject overlay, win, lose;
        public CanvasGroup sheet, actions;
        public RectTransform paper, stamp, mark;
        public Text verdict, rewardName, claimLabel;
        public Image rewardIcon;
        // 沿用铸字间对象、条件、结果三类图标。
        public Sprite objectIcon, conditionIcon, effectIcon;
        public Button claim, retry, loseMenu, winMenu;

        // 本局沿用铸字间实际库存，离开本局后不写入存档。
        public FourTypeInventory Inventory { get; private set; }
        public PieceKind? Pending { get; private set; }
        public bool Claimed { get; private set; }
        // opened 防止重新抽取，leaving 防止两个出口在同一帧重复加载。
        bool opened, leaving;
        Coroutine animationRoutine;
        Vector2 destination;

        // 一次性连接场景里的领取与退出按钮。
        void Awake()
        {
            claim.onClick.AddListener(Claim);
            retry.onClick.AddListener(()=>Leave("CreateRules"));
            loseMenu.onClick.AddListener(()=>Leave("StartMenu"));
            winMenu.onClick.AddListener(()=>Leave("StartMenu"));
        }

        // 重置本场结算。直接播放 BattleA 时使用与铸字间相同的初始库存。
        public void ResetForBattle(FourTypeInventory stock)
        {
            StopAllCoroutines();
            animationRoutine=null;
            Inventory=stock??FourTypeInventory.Sample();
            opened=leaving=Claimed=false;
            Pending=null;
            rewardIcon.enabled=true;
            overlay.SetActive(false);
            actions.interactable=false;
            actions.blocksRaycasts=false;
            winMenu.gameObject.SetActive(false);
            claimLabel.text="领取活字";
        }

        // 最后一批表现完成后进入一次。胜败共享纸面，失败页高度较短。
        public void Open(CombatOutcome outcome)
        {
            if(opened||outcome==CombatOutcome.Playing) return;
            opened=true;
            bool won=outcome==CombatOutcome.Won;
            destination=new Vector2(88,won?-395:-460);
            paper.sizeDelta=new Vector2(716,won?807:658);
            verdict.text=won?"验版通过":"退回重排";
            win.SetActive(won);
            lose.SetActive(!won);
            if(won)
            {
                Pending=Inventory.DrawReward();
                claim.interactable=Pending.HasValue;
                if(Pending.HasValue)
                {
                    var kind=Pending.Value;
                    rewardName.text=FourTypeAssembler.PieceText(kind,new TrialConfig()).Replace("\n","");
                    rewardIcon.sprite=FourTypeInventory.Accepts(1,kind)?conditionIcon:
                        FourTypeInventory.Accepts(2,kind)?objectIcon:effectIcon;
                }
                else
                {
                    rewardName.text="暂无可领取的活字";
                    rewardIcon.enabled=false;
                    winMenu.gameObject.SetActive(true);
                }
            }
            overlay.SetActive(true);
            animationRoutine=StartCoroutine(StampSequence());
        }

        // 用未缩放时间播放纸面淡入、落章、回弹和按钮揭示，整个过程由遮罩接收底层点击。
        IEnumerator StampSequence()
        {
            for(float t=0;t<.99f;t+=Time.unscaledDeltaTime)
            {
                float appear=Mathf.SmoothStep(0,1,t/.23f);
                sheet.alpha=appear;
                paper.anchoredPosition=destination+Vector2.down*(36*(1-appear));
                stamp.gameObject.SetActive(t>=.18f);
                float fall=Mathf.InverseLerp(.18f,.49f,t);
                float lift=Mathf.InverseLerp(.49f,.83f,t);
                float offset=t<.49f?Mathf.Lerp(205,-65,fall*fall):
                    Mathf.SmoothStep(-65,0,lift)+Mathf.Sin(lift*Mathf.PI)*16;
                stamp.anchoredPosition=new Vector2(288,-41+offset);
                mark.gameObject.SetActive(t>=.49f);
                actions.alpha=Mathf.InverseLerp(.78f,.99f,t);
                yield return null;
            }
            Finish();
        }

        // 跳过盖章只落到相同的最终画面，不重建奖励。
        public void Skip()
        {
            if(animationRoutine==null) return;
            StopCoroutine(animationRoutine);
            Finish();
        }

        // 正常播放与跳过共用最终坐标和按钮解锁时机。
        void Finish()
        {
            animationRoutine=null;
            paper.anchoredPosition=destination;
            stamp.anchoredPosition=new Vector2(288,-41);
            stamp.gameObject.SetActive(true);
            mark.gameObject.SetActive(true);
            sheet.alpha=actions.alpha=1;
            actions.interactable=actions.blocksRaycasts=true;
        }

        // 先锁定领取入口，核对新增实例和数量后才显示已领取及返回菜单。
        void Claim()
        {
            if(!opened||leaving||Claimed||!actions.interactable||!Pending.HasValue||!claim.interactable) return;
            claim.interactable=false;
            int before=Inventory.Count;
            Inventory.Add(Pending.Value);
            Claimed=Inventory.Count==before+1&&Inventory.Kind(before)==Pending.Value;
            if(!Claimed) { claim.interactable=true; return; }
            claimLabel.text="已领取";
            winMenu.gameObject.SetActive(true);
        }

        // 失败重开进入全新的铸字间，回菜单则结束本局。
        void Leave(string scene)
        {
            if(leaving||!opened||!actions.interactable||win.activeSelf&&Pending.HasValue&&!Claimed) return;
            leaving=true;
            actions.interactable=false;
            SceneManager.LoadScene(scene);
        }
    }
}
