using UnityEngine;using UnityEngine.SceneManagement;
[ExecuteAlways]public class StartMenuLayout:MonoBehaviour{
 public RectTransform art,safe,title,button;public RectTransform paper,stamp;public CanvasGroup imprint;
 void LateUpdate(){var c=(RectTransform)transform;float w=c.rect.width,h=c.rect.height;if(w<=0||h<=0)return;art.localScale=Vector3.one*Mathf.Max(w/900,h/1600);var r=Screen.safeArea;safe.anchorMin=new Vector2(r.x/Screen.width,r.y/Screen.height);safe.anchorMax=new Vector2(r.xMax/Screen.width,r.yMax/Screen.height);safe.offsetMin=safe.offsetMax=Vector2.zero;float scale=Mathf.Min(safe.rect.width/900,safe.rect.height/1600);title.sizeDelta=new Vector2(646,323)*scale;title.anchoredPosition=new Vector2(0,-15*scale);button.pivot=new Vector2(.5f,.5f);button.sizeDelta=new Vector2(444,111)*scale;button.anchoredPosition=new Vector2(0,195*scale);}
 public void StartGame(){SceneManager.LoadScene("CreateRules");}
}
