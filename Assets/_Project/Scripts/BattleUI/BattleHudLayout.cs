using UnityEngine;
namespace RewriteRules.BattleUI {
[ExecuteAlways]public sealed class BattleHudLayout:MonoBehaviour {
 public RectTransform safe,stage;
 void LateUpdate(){if(!safe||!stage)return;var r=Screen.safeArea;safe.anchorMin=new Vector2(r.x/Screen.width,r.y/Screen.height);safe.anchorMax=new Vector2(r.xMax/Screen.width,r.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;stage.localScale=Vector3.one*Mathf.Min(safe.rect.width/900,safe.rect.height/1600);}
}}
