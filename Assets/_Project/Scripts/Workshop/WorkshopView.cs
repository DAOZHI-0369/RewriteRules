using System;

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace RewriteRules.Workshop {
[ExecuteAlways] public sealed class WorkshopView:MonoBehaviour {
 [SerializeField] RectTransform stage,safe,world;[SerializeField] FourTypeAssembler assembler;WorkshopArt art;
 public void Open(Action<Recipe> accepted){if(!assembler)throw new InvalidOperationException("Workshop scene UI references are missing");gameObject.SetActive(true);assembler.ResetRun(new TrialConfig(),r=>{accepted(r);});}
 RectTransform Box(string name,Transform parent,float x,float y,float w,float h){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
 Sprite Sprite(string key){
#if UNITY_EDITOR
var path="Assets/_Project/Art/UI/Workshop/Sprites/"+key+".asset";var existing=UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;var t=art.Find(key);if(!t)throw new InvalidOperationException("Missing texture: "+key);var s=UnityEngine.Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100);System.IO.Directory.CreateDirectory("Assets/_Project/Art/UI/Workshop/Sprites");UnityEditor.AssetDatabase.CreateAsset(s,path);return s;
#else
throw new InvalidOperationException("UI must be authored in scene");
#endif
}
 Image Image(string name,string key,Transform parent,float x,float y,float w,float h){var r=Box(name,parent,x,y,w,h);var i=r.gameObject.AddComponent<Image>();i.sprite=Sprite(key);i.raycastTarget=false;return i;}
 Text Text(string name,string value,Transform parent,float x,float y,float w,float h,int size,Color color){var r=Box(name,parent,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;}
 public void Build(){
#if UNITY_EDITOR
art=UnityEditor.AssetDatabase.LoadAssetAtPath<WorkshopArt>("Assets/_Project/Data/Workshop/WorkshopArt.asset");if(!art)throw new InvalidOperationException("WorkshopArt catalog missing");var c=gameObject.AddComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;gameObject.AddComponent<GraphicRaycaster>();var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1600);scaler.matchWidthOrHeight=.5f;
 world=Box("Background",transform,0,0,900,1600);Image("Workshop Background","04_letterpress",world,0,0,900,1600);
 safe=Box("Safe Area",transform,0,0,900,1600);stage=Box("Assembly Stage",safe,0,0,900,1600);stage.pivot=new Vector2(.5f,.5f);stage.anchorMin=stage.anchorMax=new Vector2(.5f,.5f);stage.anchoredPosition=Vector2.zero;
 var header=Box("Opaque Header",safe,0,0,900,134);header.anchorMax=new Vector2(1,1);header.sizeDelta=new Vector2(0,134);var h=header.gameObject.AddComponent<Image>();h.color=new Color32(37,33,28,255);h.raycastTarget=false;var line=Box("Bottom Rule",header,0,132,900,2);line.anchorMax=new Vector2(1,1);line.sizeDelta=new Vector2(0,2);line.gameObject.AddComponent<Image>().color=new Color32(140,118,85,255);Text("Title","铸字间",header,48,30,300,76,41,Color.white);var floor=Text("Floor","1F",header,0,30,150,76,35,Color.white);floor.alignment=TextAnchor.MiddleRight;floor.rectTransform.anchorMin=floor.rectTransform.anchorMax=new Vector2(1,1);floor.rectTransform.anchoredPosition=new Vector2(-198,-30);
 Image("Four Type Frame","ft_frame",stage,21,484,858,347);Image("Warm Slot Bed","slot_bed_warm",stage,66,534,766,224);Image("Proof Paper","ft_paper",stage,76,797,748,255);Image("Tray","ft_tray",stage,21,1090,858,305);
 assembler=gameObject.AddComponent<FourTypeAssembler>();assembler.stage=stage;assembler.slots=new RectTransform[4];assembler.selection=new Image[4];
 for(int i=0;i<4;i++){assembler.slots[i]=Box("Slot "+(i+1),stage,67+i*191,548,190,194);var bg=assembler.slots[i].gameObject.AddComponent<Image>();bg.color=new Color(1,1,1,0);assembler.slots[i].gameObject.AddComponent<Button>();bg.sprite=Sprite("slot_deep_idle");bg.color=Color.white;assembler.selection[i]=Image("Selected","slot_deep_selected",assembler.slots[i],0,0,190,194);}
 assembler.sentence=Text("Rule Sentence","装齐四块后试印",stage,130,829,630,147,38,new Color32(25,23,21,255));assembler.sentence.resizeTextForBestFit=true;assembler.sentence.resizeTextMinSize=26;assembler.sentence.resizeTextMaxSize=38;
 var viewport=Box("Tray Viewport",stage,70,1146,760,202);viewport.gameObject.AddComponent<RectMask2D>();var v=viewport.gameObject.AddComponent<Image>();v.color=new Color(1,1,1,.001f);assembler.tray=viewport.gameObject.AddComponent<ScrollRect>();assembler.tray.viewport=viewport;assembler.trayContent=Box("Available Pieces",viewport,0,0,1200,196);assembler.tray.content=assembler.trayContent;assembler.tray.horizontal=true;assembler.tray.vertical=false;assembler.tray.movementType=ScrollRect.MovementType.Clamped;
 assembler.scrollThumb=Box("Scroll Thumb",stage,51,1380,500,4);assembler.scrollThumb.gameObject.AddComponent<Image>().color=new Color32(140,118,85,255);
 assembler.confirmFace=Image("Confirm","ft_press_dim",stage,127,1405,646,135);assembler.confirmFace.raycastTarget=true;assembler.confirm=assembler.confirmFace.gameObject.AddComponent<Button>();assembler.confirm.transition=Selectable.Transition.None;var caption=Text("Confirm Caption","完成拼装，试印规则",assembler.confirmFace.transform,10,15,626,105,34,Color.white);caption.alignment=TextAnchor.MiddleCenter;
 assembler.normalFace=Sprite("ft_press_ready");assembler.lockedFace=Sprite("ft_press_dim");assembler.pressedFace=Sprite("ft_press_down");assembler.slug=Sprite("ft_slug");assembler.dimSlug=Sprite("ft_slug_dim");assembler.objectIcon=Sprite("type_target");assembler.conditionIcon=Sprite("type_condition");assembler.resultIcon=Sprite("type_effect");assembler.imprint=Image("Pass Imprint","ft_pass",stage,645,924,133,99);assembler.stamp=Image("Stamp","stamp_red",stage,631,804,150,150);
 if(!FindObjectOfType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));Layout();
#endif
}
 void LateUpdate(){Layout();}
 void Layout(){if(!safe)return;var c=(RectTransform)transform;float w=c.rect.width,h=c.rect.height;var a=Screen.safeArea;safe.anchorMin=new Vector2(a.x/Screen.width,a.y/Screen.height);safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;stage.localScale=Vector3.one*Mathf.Min(safe.rect.width/900,safe.rect.height/1600);world.anchorMin=world.anchorMax=new Vector2(.5f,.5f);world.pivot=new Vector2(.5f,.5f);world.anchoredPosition=Vector2.zero;world.localScale=Vector3.one*Mathf.Max(w/900,h/1600);}

}
}
