using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using RewriteRules.Workshop;
using RewriteRules.Battle;

namespace RewriteRules.BattleUI
{
    // 楼层验版单。战果由核心提交，动画只决定何时允许点击出口。
    public sealed class FloorSettlement : MonoBehaviour
    {
        // 覆盖在战斗舞台上的独立图层，背景固定，仅纸面和章柄移动。
        public GameObject overlay, win, lose;
        public CanvasGroup sheet, actions;
        public RectTransform paper, stamp, mark;
        public Text verdict, claimLabel, rewardTitle, scrollHint;
        public ScrollRect rewardScroll;
        [Min(1)] public int rewardCount=2;
        // 沿用铸字间对象、条件、结果三类图标。
        public Sprite objectIcon, conditionIcon, effectIcon;
        public Button claim, retry, loseMenu, winMenu;

        System.Action<FloorAction> submit;
        bool opened, leaving, victory;
        Coroutine animationRoutine;
        Vector2 destination;

        // 一次性连接场景里的领取与退出按钮。
        void Awake()
        {
            claim.onClick.AddListener(() => Submit(FloorAction.Claim));
            retry.onClick.AddListener(() => Submit(FloorAction.Retry));
            loseMenu.onClick.AddListener(() => Submit(FloorAction.Menu));
            winMenu.onClick.AddListener(() => Submit(FloorAction.Menu));
        }

        // 只清理展示状态。库存与结算由流程层维护。
        public void ResetForBattle(System.Action<FloorAction> onSubmit)
        {
            StopAllCoroutines();
            animationRoutine = null;
            submit = onSubmit;
            opened = leaving = victory = false;
            overlay.SetActive(false);
            actions.interactable=false;
            actions.blocksRaycasts=false;
            winMenu.gameObject.SetActive(false);
            claimLabel.text="领取活字";
        }

        // 最后一批表现完成后进入一次。胜败共享纸面，失败页高度较短。
        public void Open(CombatOutcome outcome, int floor, bool finalFloor, IReadOnlyList<PieceKind> rewards)
        {
            if(opened||outcome==CombatOutcome.Playing) return;
            opened=true;
            bool won = victory = outcome == CombatOutcome.Won;
            destination=new Vector2(88,won?-395:-460);
            paper.sizeDelta=new Vector2(716,won?807:658);
            verdict.text=won?"验版通过":"退回重排";
            win.SetActive(won);
            lose.SetActive(!won);
            foreach(var label in overlay.GetComponentsInChildren<Text>(true))
            {
                if(label.name=="Floor") label.text=floor+"F";
                if(label.text=="进度") label.text="奖励";
            }
            if(won)
            {
                claimLabel.text=finalFloor?"领取并返回":"领取并上楼";
                if(finalFloor) verdict.text="全部通关";
                claim.interactable=true;
            }
            overlay.SetActive(true);
            if(won) BindRewards(rewards);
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

        void BindRewards(IReadOnlyList<PieceKind> rewards)
        {
            var content=rewardScroll.content;
            while(content.childCount<rewards.Count)
                Instantiate(content.GetChild(0),content,false).name="Reward Row "+(content.childCount);
            for(int i=0;i<content.childCount;i++)
            {
                var row=content.GetChild(i);
                row.gameObject.SetActive(i<rewards.Count);
                if(i<rewards.Count)
                    ShowReward(rewards[i],row.GetComponentInChildren<Text>(true),
                        row.Find("Type Icon").GetComponent<Image>());
            }
            rewardTitle.text="奖励（"+rewards.Count+"）";
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            rewardScroll.StopMovement();
            content.anchoredPosition=Vector2.zero;
            rewardScroll.vertical=content.rect.height>rewardScroll.viewport.rect.height+.5f;
            scrollHint.gameObject.SetActive(rewardScroll.vertical);
        }

        void ShowReward(PieceKind kind,Text label,Image icon)
        {
            label.text=PieceCatalog.Current.Get(kind).Text.Replace("\n","");
            label.resizeTextForBestFit=true;
            label.resizeTextMaxSize=label.fontSize;
            label.resizeTextMinSize=14;
            icon.sprite=FourTypeInventory.Accepts(1,kind)?conditionIcon:
                FourTypeInventory.Accepts(3,kind)?effectIcon:objectIcon;
        }

        // 动画未结束或已经提交时，不响应重复点击。
        void Submit(FloorAction action)
        {
            if (!opened || leaving || !actions.interactable) return;
            if (victory != (action == FloorAction.Claim)) return;
            leaving = true;
            actions.interactable = false;
            submit(action);
        }
    }
}
