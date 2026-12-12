using System;
using System.Collections;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RewriteRules.Workshop
{
    public sealed class FourTypeAssembler : MonoBehaviour
    {
        public RectTransform stage, trayContent, scrollThumb;
        public RectTransform[] slots;
        public Image[] selection;
        public ScrollRect tray;
        public Button confirm;
        public Image confirmFace, stamp, imprint;
        public Sprite normalFace, lockedFace, pressedFace, slug, dimSlug, objectIcon, conditionIcon, resultIcon;
        public Text sentence;
        public bool seedLikePreview = false;
        private TrialConfig config;
        private Action<Recipe> accepted;
        private FourTypeInventory stock;
        private GameObject[] installed = new GameObject[4];
        private GameObject ghost;
        private int selected;
        private bool stamping, wired;
        private static readonly Color Ink=new Color32(25,23,21,255);
        private readonly Vector2 stampTop=new Vector2(631,-804), stampHit=new Vector2(631,-818-12);

        public void ResetRun(TrialConfig numbers,Action<Recipe> onAccepted,FourTypeInventory providedInventory=null)
        {
            StopAllCoroutines();
            config=numbers??new TrialConfig(); accepted=onAccepted;
            stock=providedInventory??FourTypeInventory.Sample(); selected=0; stamping=false;
            if(seedLikePreview && providedInventory==null)
            {
                stock.TryPlace(1,4); stock.TryPlace(2,3); stock.TryPlace(3,6);
            }
            if(!wired)
            {
                wired=true;
                for(int i=0;i<slots.Length;i++)
                {
                    int n=i; slots[n].GetComponent<Button>().onClick.AddListener(()=>Select(n));
                }
                confirm.onClick.AddListener(Confirm);
                tray.onValueChanged.AddListener(_=>UpdateScrollThumb());
            }
            stamp.gameObject.SetActive(false); imprint.gameObject.SetActive(false);
            stamp.rectTransform.anchoredPosition=stampTop;
            stamp.canvasRenderer.SetAlpha(1); imprint.canvasRenderer.SetAlpha(1);
            tray.horizontal=true; tray.StopMovement(); tray.horizontalNormalizedPosition=0;
            Refresh(true);
        }
        private void Select(int slot)
        {
            if(stamping) return;
            if(selected==slot && stock.Slot(slot)>=0) stock.Remove(slot);
            selected=slot; Refresh(false);
        }
        private void Install(int slot,int id)
        {
            if(stamping || !stock.TryPlace(slot,id)) return;
            selected=slot;
            for(int i=0;i<4;i++)
                if(stock.Slot(i)<0) {selected=i;break;}
            Refresh(false);
        }
        private void Refresh(bool resetScroll)
        {
            float pct=resetScroll?0:tray.horizontalNormalizedPosition;
            for(int i=0;i<4;i++)
            {
                selection[i].enabled=i==selected;
                if(installed[i]) HideAndDestroy(installed[i]);
                int id=stock.Slot(i);
                if(id>=0) installed[i]=Piece(slots[i],stock.Kind(id),0,0,184,180,false);
            }
            for(int i=trayContent.childCount-1;i>=0;i--) HideAndDestroy(trayContent.GetChild(i).gameObject);
            // Non-matching types are omitted; illegal relative objects stay visible but grey in slot 1.
            int item=0;
            for(int id=0;id<stock.Count;id++)
            {
                if(!stock.InTray(id)) continue;
                PieceKind kind=stock.Kind(id);
                if(selected==0 ? !FourTypeInventory.Accepts(2,kind) : !FourTypeInventory.Accepts(selected,kind))
                    continue;
                bool allowed=stock.CanPlace(selected,id);
                var obj=Piece(trayContent,kind,item*244+17,2,192,181,!allowed);
                // Grey pieces must still forward horizontal gestures, without having a valid drag/place action.
                var graphic=obj.GetComponent<Image>();graphic.raycastTarget=true;
                var btn=obj.AddComponent<Button>();btn.targetGraphic=graphic;btn.transition=Selectable.Transition.None;
                btn.navigation=new Navigation{mode=Navigation.Mode.None};
                int pieceId=id;
                if(allowed) btn.onClick.AddListener(()=>Install(selected,pieceId));
                var drag=obj.AddComponent<FourTypeDrag>();
                drag.Init(this,tray,pieceId,allowed);
                item++;
            }
            trayContent.sizeDelta=new Vector2(Mathf.Max(760,item*244),196);
            Canvas.ForceUpdateCanvases();
            tray.horizontalNormalizedPosition=Mathf.Clamp01(pct);
            UpdateScrollThumb();
            bool valid=stock.TryRecipe(out Recipe rule);
            sentence.text=valid?rule.Sentence(config):"装齐四块后试印";
            confirm.interactable=valid && !stamping;
            confirmFace.sprite=valid?normalFace:lockedFace;
        }
        private void UpdateScrollThumb()
        {
            float viewport=tray.viewport.rect.width, content=trayContent.rect.width;
            if(viewport<=0 || content<=0) return;
            scrollThumb.gameObject.SetActive(content>viewport+1);
            float width=Mathf.Clamp(viewport/content,0.1f,1f)*798;
            scrollThumb.sizeDelta=new Vector2(width,4);
            scrollThumb.anchoredPosition=new Vector2(51+(798-width)*Mathf.Clamp01(tray.horizontalNormalizedPosition),-1380);
        }
        private static void HideAndDestroy(GameObject obj) {obj.SetActive(false);Destroy(obj);}
        // 盖章后将同一份库存传给战斗，避免重建时丢失装配位置。
        public FourTypeInventory Stock => stock;

        // 结算奖励与铸字间共用活字名称和数值，界面各自决定换行。
        public static string PieceText(PieceKind k,TrialConfig config)
        {
            switch(k)
            {
                case PieceKind.Player:return "我方";
                case PieceKind.Enemy:return "敌方";
                case PieceKind.TriggerSelf:return "触发者\n自己";
                case PieceKind.TriggerOpposite:return "触发者的\n对方";
                case PieceKind.Prepare:return "使用整备";
                case PieceKind.Attack:return "发起攻击";
                case PieceKind.LoseLife:return "失去 "+config.ruleDamage+"\n点生命";
                default:return "回复 "+config.ruleHeal+"\n点生命";
            }
        }
        private GameObject Piece(Transform parent,PieceKind kind,float x,float y,float w,float h,bool dim)
        {
            var r=Box(parent,"活字 "+kind,x,y,w,h);
            var img=r.gameObject.AddComponent<Image>();
            img.sprite=dim?dimSlug:slug;img.raycastTarget=false;
            var ic=Box(r,"图标",(w-65)/2,18,65,65).gameObject.AddComponent<Image>();
            ic.sprite=FourTypeInventory.Accepts(2,kind)?objectIcon:FourTypeInventory.Accepts(1,kind)?conditionIcon:resultIcon;
            ic.preserveAspect=true;ic.raycastTarget=false;
            if(dim) ic.color=new Color32(130,130,130,130);
            var t=Box(r,"文字",8,86,w-16,66).gameObject.AddComponent<Text>();
            t.font=sentence.font;t.text=PieceText(kind,config);t.fontSize=25;t.color=Ink;t.fontStyle=FontStyle.Bold;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
            return r.gameObject;
        }
        static RectTransform Box(Transform p,string n,float x,float y,float w,float h)
        {
            var go=new GameObject(n,typeof(RectTransform));
            var t=go.GetComponent<RectTransform>();t.SetParent(p,false);
            t.anchorMin=t.anchorMax=t.pivot=new Vector2(0,1);
            t.anchoredPosition=new Vector2(x,-y);t.sizeDelta=new Vector2(w,h);
            return t;
        }

        internal bool BeginPieceDrag(int id,PointerEventData e)
        {
            if(stamping || ghost || !stock.InTray(id)) return false;
            ghost=Piece(stage,stock.Kind(id),0,0,154,153,false);
            var alpha=ghost.AddComponent<CanvasGroup>();alpha.alpha=.87f;alpha.blocksRaycasts=false;
            MoveGhost(e);
            return true;
        }
        internal void MoveGhost(PointerEventData e)
        {
            if(ghost && RectTransformUtility.ScreenPointToLocalPointInRectangle(stage,e.position,e.pressEventCamera,out Vector2 local))
            {
                local+=Vector2.Scale(stage.rect.size,stage.pivot);
                local.y-=stage.rect.height;
                ((RectTransform)ghost.transform).anchoredPosition=local+new Vector2(-77,83);
            }
        }
        internal void EndPieceDrag(int id,PointerEventData e)
        {
            if(!ghost) return;
            HideAndDestroy(ghost);ghost=null;
            if(stamping) return;
            for(int j=0;j<slots.Length;j++)
            {
                if(!RectTransformUtility.RectangleContainsScreenPoint(slots[j],e.position,e.pressEventCamera)) continue;
                if(stock.CanPlace(j,id)) Install(j,id);
                return; // An invalid drop leaves the exact same inventory state.
            }
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            if(ghost){HideAndDestroy(ghost);ghost=null;}
        }
        private void Confirm()
        {
            if(stamping || !stock.TryRecipe(out Recipe r)) return;
            stamping=true;
            confirm.interactable=false;confirmFace.sprite=pressedFace;
            if(ghost){HideAndDestroy(ghost);ghost=null;}
            tray.StopMovement();
            tray.horizontal=false;
            StartCoroutine(StampAndEnter(r));
        }
        private IEnumerator StampAndEnter(Recipe recipe)
        {
            yield return new WaitForSecondsRealtime(.14f);
            confirmFace.sprite=normalFace;
            stamp.rectTransform.anchoredPosition=stampHit+Vector2.up*176;
            stamp.gameObject.SetActive(true);
            yield return SlideStamp(stamp.rectTransform.anchoredPosition,stampHit,.25f,false);
            imprint.gameObject.SetActive(true);imprint.canvasRenderer.SetAlpha(1);
            yield return new WaitForSecondsRealtime(.06f);
            yield return SlideStamp(stampHit,stampHit+Vector2.up*140,.26f,true);
            stamp.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(.44f);
            accepted?.Invoke(recipe);
        }
        private IEnumerator SlideStamp(Vector2 a,Vector2 b,float duration,bool lift)
        {
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float x=Mathf.SmoothStep(0,1,t/duration);
                stamp.rectTransform.anchoredPosition=Vector2.LerpUnclamped(a,b,x);
                stamp.canvasRenderer.SetAlpha(lift?1-Mathf.InverseLerp(.48f,1,x):Mathf.InverseLerp(0,.2f,x));
                yield return null;
            }
            stamp.rectTransform.anchoredPosition=b;
        }
    }
}
