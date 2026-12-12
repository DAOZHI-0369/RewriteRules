using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    // 规则条、固定卡和规则簿共用装备顺序快照，重复的规则原文也各占一个位置。
    public sealed class BattleRulesView : MonoBehaviour
    {
        // 战斗舞台上预置的规则入口、六个可见行和两个阅读面板。
        public GameObject strip, detail, book;
        public Button open, closeDetail, closeBook;
        public Button[] rows;
        // 列表只在超出可见区域时滚动，正文按实际字体测量高度。
        public ScrollRect listScroll, detailScroll, bookScroll;
        public Text detailTitle, detailBody, bookBody;
        // 固定态仅描边，触发态覆盖固定态，结束后重新按选中位置绘制。
        public Sprite idle, pinned, fired, dimDot, redDot;
        [Min(0)] public float flashSeconds=.30f;
        // 运行时只为超过预置容量的实际装备补行。
        readonly List<Button> entries=new List<Button>();
        string[] sentences=new string[0];
        int selected=-1, glowing=-1;
        public bool Modal => book.activeSelf;
        public int Highlight => glowing;

        // 创建每个槽唯一的点击回调，避免重新开战时反复订阅。
        void Awake()
        {
            foreach(var row in rows) Register(row);
            open.onClick.AddListener(()=>ShowBook(true));
            closeBook.onClick.AddListener(()=>ShowBook(false));
            closeDetail.onClick.AddListener(()=>Pin(-1));
        }

        // 行位置是本场规则实例的标识，编号仅供显示。
        void Register(Button row)
        {
            int index=entries.Count;
            entries.Add(row);
            row.onClick.AddListener(()=>Pin(index));
        }

        // 新战斗清掉旧面板与选择。正式调用传入铸字间生成的完整原文。
        public void Bind(string[] texts)
        {
            sentences=(string[])texts.Clone();
            selected=glowing=-1;
            detail.SetActive(false);
            book.SetActive(false);
            strip.SetActive(texts.Length>0);
            while(entries.Count<texts.Length)
            {
                var copy=Instantiate(rows[0],listScroll.content);
                copy.name="Rule "+(entries.Count+1);
                ((RectTransform)copy.transform).anchoredPosition=new Vector2(0,-53*entries.Count);
                Register(copy);
            }
            for(int i=0;i<entries.Count;i++)
                entries[i].gameObject.SetActive(i<texts.Length);
            listScroll.content.sizeDelta=new Vector2(139,53*texts.Length);
            ResetScroll(listScroll);
            var lines=new string[texts.Length];
            for(int i=0;i<texts.Length;i++) lines[i]=(i+1).ToString("00")+"    "+texts[i];
            bookBody.text=string.Join("\n\n",lines);
            Paint();
        }

        // 关闭规则簿不会改变固定项。模态层拦截点击并禁止键盘提交底层按钮。
        public void ShowBook(bool visible)
        {
            if(visible&&(!open.interactable||!strip.activeSelf)) return;
            book.SetActive(visible);
            if(visible) Fit(bookScroll,bookBody);
            GetComponent<BattleHud>().SetBusy(visible||!open.interactable);
            GetComponent<BattleHud>().statusButton.interactable=!visible&&open.interactable;
        }

        // 结算期间仍可看固定卡，禁止打开会抢占输入的规则簿。
        public void SetReady(bool ready)
        {
            open.interactable=ready;
            GetComponent<BattleHud>().statusButton.interactable=ready&&!Modal;
        }

        // 同一编号再次点击即收起，切换时从新正文首行开始。
        void Pin(int index)
        {
            if(Modal) return;
            selected=index==selected?-1:index;
            detail.SetActive(selected>=0);
            if(selected>=0)
            {
                detailTitle.text="规则 "+(selected+1).ToString("00");
                detailBody.text=sentences[selected];
                Fit(detailScroll,detailBody);
            }
            Paint();
        }

        // 使用正文的真实换行高度扩展滚动内容，保留固定字号。
        static void Fit(ScrollRect scroll,Text body)
        {
            Canvas.ForceUpdateCanvases();
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(scroll.viewport.rect.height,body.preferredHeight+12));
            ResetScroll(scroll);
        }

        // 清除上次拖动的惯性与偏移。
        static void ResetScroll(ScrollRect scroll)
        {
            scroll.StopMovement();
            scroll.content.anchoredPosition=Vector2.zero;
        }

        // 播放队列传入真实来源位置，-1 表示高亮结束。
        public void Light(int index) { glowing=index; Paint(); }

        // 统一刷新底图、圆点、编号。触发不会修改固定卡的内容。
        void Paint()
        {
            for(int i=0;i<sentences.Length;i++)
            {
                var row=entries[i];
                bool lit=i==glowing;
                row.image.sprite=lit?fired:i==selected?pinned:idle;
                var label=row.GetComponentInChildren<Text>(true);
                label.text=(i+1).ToString("00");
                label.color=lit?new Color32(57,39,26,255):new Color32(251,230,194,255);
                row.transform.Find("Dot").GetComponent<Image>().sprite=lit?redDot:dimDot;
            }
        }
    }
}
