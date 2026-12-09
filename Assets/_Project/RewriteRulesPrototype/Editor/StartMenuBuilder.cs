using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;
public static class StartMenuBuilder {
 [MenuItem("RewriteRules/Build Start Menu")] public static void Build(){
 AssetDatabase.Refresh();var current=SceneManager.GetActiveScene();if(current.isDirty)EditorSceneManager.SaveScene(current);
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var cam=new GameObject("Main Camera",typeof(Camera)).GetComponent<Camera>();cam.tag="MainCamera";cam.backgroundColor=new Color32(241,225,190,255);cam.clearFlags=CameraClearFlags.SolidColor;new GameObject("Directional Light",typeof(Light)).GetComponent<Light>().type=LightType.Directional;
 var go=new GameObject("Start Menu",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(StartMenuLayout));var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1600);scaler.matchWidthOrHeight=.5f;var layout=go.GetComponent<StartMenuLayout>();
 layout.art=Rect("Cover Artwork",go.transform,new Vector2(900,1600));layout.safe=Rect("Safe Area",go.transform,Vector2.zero);
var obj0=Layer("00_Factory_Static",layout.art,0f,0f,900f,1600f,900f,1600f);
var obj76=Layer("Cloud_1",layout.art,22f,303f,243f,89f,243f,89f);
Animate(obj76,"cloud",1,43f,4f,0f,0f,0f);
var obj184=Layer("Cloud_2",layout.art,724f,206f,202f,74f,202f,74f);
Animate(obj184,"cloud",1,38f,8f,0f,0f,0f);
var obj295=Layer("Cloud_3",layout.art,9f,965f,188f,69f,188f,69f);
Animate(obj295,"cloud",1,46f,5f,0f,0f,0f);
var obj404=Layer("Crane_4Frames",layout.art,1050f,116f,82f,52f,82f,52f);
Animate(obj404,"frames",4,0f,0f,0f,0f,0f);
var obj520=Layer("Paper_Upper_Main",layout.art,411f,372f,363f,229f,363f,229f);
Animate(obj520,"paper",1,0f,0f,0.0f,337f,45f);
var obj646=Layer("Paper_Upper_Right",layout.art,713f,488f,211f,120f,211f,120f);
Animate(obj646,"paper",1,0f,0f,0.63f,182f,29f);
var obj774=Layer("Paper_Upper_Behind",layout.art,571f,513f,142f,100f,142f,100f);
Animate(obj774,"paper",1,0f,0f,1.26f,104f,28f);
var obj903=Layer("Paper_Left_Long",layout.art,-24f,722f,306f,281f,306f,281f);
Animate(obj903,"paper",1,0f,0f,1.8900000000000001f,277f,29f);
var obj1043=Layer("Paper_Left_Wind",layout.art,-11f,633f,198f,133f,198f,133f);
Animate(obj1043,"paper",1,0f,0f,2.52f,167f,80f);
var obj1171=Layer("Paper_Diagonal",layout.art,333f,610f,163f,126f,163f,126f);
Animate(obj1171,"paper",1,0f,0f,3.15f,156f,23f);
var obj1298=Layer("Upper_Reader_4Frames",layout.art,461f,698f,73f,83f,73f,83f);
Animate(obj1298,"frames",4,0f,0f,0f,0f,0f);
var obj1422=Layer("Upper_Rail_Occluder",layout.art,464f,758f,76f,43f,76f,43f);
var obj1501=Layer("Paper_Press",layout.art,329f,1001f,248f,248f,248f,248f);
Animate(obj1501,"feed",1,0f,0f,0f,0f,0f);
var obj1619=Layer("Stamp_Imprint",layout.art,446f,1101f,65f,32f,65f,32f);
Animate(obj1619,"imprint",1,0f,0f,0f,0f,0f);
var obj1738=Layer("Press_Lip",layout.art,373f,998f,256f,64f,256f,64f);
var obj1809=Layer("Stamp_Body",layout.art,455f,1017f,68f,68f,68f,68f);
Animate(obj1809,"stamp",1,0f,0f,0f,0f,0f);
var obj1923=Layer("Upper_Greeter_4Frames",layout.art,655f,463f,127f,109f,127f,109f);
Animate(obj1923,"frames",4,0f,0f,0f,0f,0f);
var obj2052=Layer("Occluder_Wave_Balcony",layout.art,637f,550f,138f,36f,138f,36f);
var obj2135=Layer("Fan_Only",layout.art,565f,1004f,181f,174f,181f,174f);
Animate(obj2135,"fan",1,0f,0f,0f,59f,95f);
var obj2251=Layer("Boss_Body_Static",layout.art,565f,1004f,181f,174f,181f,174f);
var obj2332=Layer("Queue_Seal_4",layout.art,280f,1135f,102f,135f,102f,135f);
Animate(obj2332,"hop",1,0f,0f,0.48f,0f,0f);
var obj2453=Layer("Queue_Seal_3",layout.art,193f,1104f,121f,179f,121f,179f);
Animate(obj2453,"hop",1,0f,0f,0.32f,0f,0f);
var obj2574=Layer("Queue_Seal_2",layout.art,115f,1137f,119f,159f,119f,159f);
Animate(obj2574,"hop",1,0f,0f,0.16f,0f,0f);
var obj2695=Layer("Queue_Seal_1",layout.art,17f,1089f,131f,223f,131f,223f);
Animate(obj2695,"hop",1,0f,0f,0.0f,0f,0f);
var obj2814=Layer("Ground_Courier_4Frames",layout.art,-120f,1257f,99f,112f,99f,112f);
Animate(obj2814,"frames",4,0f,0f,0f,0f,0f);
var obj2944=Layer("Title",layout.safe,129f,15f,646f,323f,646f,323f);
layout.title=obj2944.rectTransform;layout.title.anchorMin=layout.title.anchorMax=new Vector2(.5f,1);layout.title.pivot=new Vector2(.5f,1);
var obj3152=Layer("Start_Button_Blank",layout.safe,302f,1368f,296f,74f,296f,74f);
var start=obj3152;layout.button=start.rectTransform;layout.button.anchorMin=layout.button.anchorMax=new Vector2(.5f,0);start.raycastTarget=true;var btn=start.gameObject.AddComponent<Button>();UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick,layout.StartGame);
 var text=Rect("开始爬塔",start.transform,Vector2.zero);text.anchorMin=Vector2.zero;text.anchorMax=Vector2.one;text.offsetMin=text.offsetMax=Vector2.zero;var txt=text.gameObject.AddComponent<Text>();txt.font=Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");txt.text="开始爬塔";txt.fontSize=48;txt.resizeTextForBestFit=true;txt.resizeTextMinSize=20;txt.resizeTextMaxSize=48;txt.alignment=TextAnchor.MiddleCenter;txt.color=new Color32(255,242,211,255);txt.raycastTarget=false;
 new GameObject("EventSystem",typeof(UnityEngine.EventSystems.EventSystem),typeof(UnityEngine.EventSystems.StandaloneInputModule));var bird=layout.art.Find("Crane_4Frames");for(int k=1;k<3;k++){var clone=UnityEngine.Object.Instantiate(bird.gameObject,layout.art);clone.name="Crane_4Frames_"+k;var r=(RectTransform)clone.transform;r.anchoredPosition+=new Vector2(-65*k,-34*k);r.localScale=Vector3.one*(k==1?.86f:.72f);clone.transform.SetSiblingIndex(bird.GetSiblingIndex()+k);}Canvas.ForceUpdateCanvases();EditorSceneManager.SaveScene(scene,"Assets/_Project/Scenes/StartMenu.unity");
 var list=new System.Collections.Generic.List<EditorBuildSettingsScene>();list.Add(new EditorBuildSettingsScene("Assets/_Project/Scenes/StartMenu.unity",true));list.Add(new EditorBuildSettingsScene("Assets/_Project/Scenes/SampleScene.unity",true));foreach(var s in EditorBuildSettings.scenes)if(s.path!=list[0].path&&s.path!=list[1].path)list.Add(s);EditorBuildSettings.scenes=list.ToArray();}
 static void Animate(Image i,string mode,int count,float ax,float ay,float phase,float px,float py){var a=i.gameObject.AddComponent<CoverLayerMotion>();a.mode=mode;a.frames=count;a.amplitude=new Vector2(ax,ay);a.phase=phase;if(px!=0||py!=0){var r=i.rectTransform;var old=r.pivot;r.pivot=new Vector2(px/r.sizeDelta.x,1-py/r.sizeDelta.y);r.anchoredPosition+=new Vector2(px,-py);}}
 static Image Layer(string n,Transform parent,float x,float y,float w,float h,float cropW,float cropH){var path="Assets/_Project/Background/CoverFinal/"+n+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.npotScale=TextureImporterNPOTScale.None;imp.SaveAndReimport();var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var sprite=Sprite.Create(tex,new Rect(0,tex.height-cropH,cropW,cropH),new Vector2(0,1),100);var existing=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Background/CoverFinal/"+n+".asset");if(existing!=null){UnityEngine.Object.DestroyImmediate(sprite);sprite=existing;}else AssetDatabase.CreateAsset(sprite,"Assets/_Project/Background/CoverFinal/"+n+".asset");var r=Rect(n,parent,new Vector2(w,h));r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);var image=r.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
 static RectTransform Rect(string n,Transform p,Vector2 size){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.sizeDelta=size;return r;}
 static Image Pic(string n,string file,Transform p,Vector2 pos,Vector2 size){var path="Assets/_Project/Background/Cover/"+file+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.SaveAndReimport();var r=Rect(n,p,size);r.anchoredPosition=pos;var image=r.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);image.raycastTarget=false;return image;}
}
