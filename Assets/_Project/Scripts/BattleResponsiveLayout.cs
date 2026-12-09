using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class BattleResponsiveLayout : MonoBehaviour
{
    // Optional normalized safe-area override for device previews in the editor.
    public bool previewSafeArea;
    public Rect previewArea = new Rect(0, 0.04f, 1, 0.92f);
    RectTransform canvasRect;

    void OnEnable() { ApplyLayout(); }
    void LateUpdate() { ApplyLayout(); }

    void Place(string name, float x, float y, float width, float height)
    {
        var child = transform.Find(name) as RectTransform;
        if (!child) return;
        child.anchorMin = child.anchorMax = new Vector2(0, 1);
        child.pivot = new Vector2(0, 1);
        child.anchoredPosition = new Vector2(x, -y);
        child.sizeDelta = new Vector2(width, height);
    }

    public void ApplyLayout()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (!canvas || Screen.width == 0 || Screen.height == 0) return;
        canvasRect = canvas.transform as RectTransform;
        float cw = canvasRect.rect.width, ch = canvasRect.rect.height;
        if (cw <= 0 || ch <= 0) return;
        Rect safe = Screen.safeArea;
        Rect area = previewSafeArea ? previewArea : new Rect(safe.x / Screen.width,
            safe.y / Screen.height, safe.width / Screen.width, safe.height / Screen.height);
        var frame = (RectTransform)transform;
        frame.anchorMin = area.min;
        frame.anchorMax = area.max;
        frame.offsetMin = frame.offsetMax = Vector2.zero;
        float width = cw * area.width, height = ch * area.height;
        float content = Mathf.Min(width, 1000f);
        float left = (width - content) * 0.5f;
        float scale = Mathf.Min(content / 900f, height / 1250f);
        float pad = 30 * scale;
        float header = 175 * scale;
        float bottom = 335 * scale;
        float bottomY = height - bottom;
        float middleTop = header + 25 * scale;
        float middleHeight = Mathf.Max(100, bottomY - middleTop);

        Place("Floor Header", left + pad, 22 * scale, content - 2 * pad, header);
        Place("Floor Name", left + 60 * scale, 38 * scale, content - 120 * scale, 65 * scale);
        Place("Enemy Intent", left + 60 * scale, 105 * scale, content - 120 * scale, 55 * scale);

        float size = Mathf.Min(content * 0.42f, middleHeight * 0.66f, 440 * scale);
        float feet = middleTop + middleHeight * 0.76f;
        float centerLeft = left + content * 0.265f;
        float centerRight = left + content * 0.735f;
        Place("Player - 校字工", centerLeft - size / 2, feet - size, size, size);
        Place("Enemy - 盖章员", centerRight - size / 2, feet - size, size, size);
        Place("Player HP", centerLeft - content * .23f, feet + 22 * scale, content * .46f, 65 * scale);
        Place("Enemy HP", centerRight - content * .23f, feet + 22 * scale, content * .46f, 65 * scale);

        Place("Rule Panel", left + pad, bottomY, content - pad * 2, 180 * scale);
        Place("Rule Text", left + 55 * scale, bottomY + 20 * scale, content - 110 * scale, 70 * scale);
        Place("Rule Hint", left + 55 * scale, bottomY + 90 * scale, content - 110 * scale, 55 * scale);
        string[] actions = { "重斩", "三连", "架势" };
        float gap = 16 * scale;
        float buttonWidth = (content - 2 * pad - 2 * gap) / 3;
        for (int i = 0; i < actions.Length; i++)
        {
            float x = left + pad + i * (buttonWidth + gap);
            Place("Action " + actions[i], x, bottomY + 215 * scale, buttonWidth, 105 * scale);
            Place("Label " + actions[i], x, bottomY + 220 * scale, buttonWidth, 90 * scale);
        }
        foreach (var text in GetComponentsInChildren<Text>())
        {
            int basis = text.name == "Floor Name" || text.name.StartsWith("Label ") ? 40 :
                text.name == "Rule Hint" ? 27 : text.name.EndsWith("HP") ? 35 : 32;
            text.fontSize = Mathf.RoundToInt(basis * scale);
        }

        var background = canvas.transform.Find("Hall Background") as RectTransform;
        if (background)
        {
            // Cover: fill every aspect ratio without stretching the illustration.
            float cover = Mathf.Max(cw / 900f, ch / 1600f);
            background.anchorMin = background.anchorMax = new Vector2(.5f, .5f);
            background.pivot = new Vector2(.5f, .5f);
            background.anchoredPosition = Vector2.zero;
            background.sizeDelta = new Vector2(900, 1600) * cover;
        }
    }
}
