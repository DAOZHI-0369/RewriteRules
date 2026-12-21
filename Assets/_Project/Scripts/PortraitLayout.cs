using UnityEngine;

namespace RewriteRules
{
    // 三个场景共用 900 × 1600 设计稿。背景铺满屏幕，交互内容完整放入安全区。
    public static class PortraitLayout
    {
        public static float FitSafeArea(RectTransform safe)
        {
            if (Screen.width <= 0 || Screen.height <= 0)
                return 1f;

            Rect area = Screen.safeArea;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            return Mathf.Min(safe.rect.width / 900f, safe.rect.height / 1600f);
        }

        public static void FillBackground(RectTransform background, Rect viewport)
        {
            float scale = Mathf.Max(viewport.width / 900f, viewport.height / 1600f);
            background.localScale = Vector3.one * scale;
        }
    }
}