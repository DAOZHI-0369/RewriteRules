using RewriteRules;
using RewriteRules.Battle;
using UnityEngine;

[ExecuteAlways]
public class StartMenuLayout : MonoBehaviour
{
    public RectTransform art, safe, title, button;
    public RectTransform paper, stamp;
    public CanvasGroup imprint;

    private void LateUpdate()
    {
        Rect viewport = ((RectTransform)transform).rect;
        if (viewport.width <= 0 || viewport.height <= 0)
            return;

        PortraitLayout.FillBackground(art, viewport);
        float scale = PortraitLayout.FitSafeArea(safe);
        title.sizeDelta = new Vector2(646, 323) * scale;
        title.anchoredPosition = new Vector2(0, -15 * scale);
        button.pivot = new Vector2(.5f, .5f);
        button.sizeDelta = new Vector2(444, 111) * scale;
        button.anchoredPosition = new Vector2(0, 195 * scale);
    }

    // 开始按钮的场景事件入口。只有新开一局才清空楼层和库存。
    public void StartGame()
    {
        RunFlow.StartGame();
    }
}
