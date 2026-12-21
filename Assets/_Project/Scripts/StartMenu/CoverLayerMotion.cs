using UnityEngine;
using UnityEngine.UI;

// 按原有时序播放菜单图层动画，使用非缩放时间。

public class CoverLayerMotion : MonoBehaviour
{
    public string mode;
    public int frames = 1;
    public Vector2 amplitude;
    public float phase;
    RectTransform r;
    Vector2 origin;
    Sprite[] sprites;

    private void Start()
    {
        r = (RectTransform)transform;
        origin = r.anchoredPosition;
        if (frames > 1)
        {
            var im = GetComponent<Image>();
            var s = im.sprite;
            var rect = s.rect;
            sprites = new Sprite[frames];
            for (int i = 0; i < frames; i++)
                sprites[i] = Sprite.Create(s.texture,
                                           new Rect(rect.x + i * rect.width, rect.y, rect.width, rect.height),
                                           new Vector2(0, 1), 100);
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime, p = (t + .45f) % 5;
        float feed = p < .18f    ? 0
                     : p < 1.58f ? Mathf.InverseLerp(.18f, 1.58f, p)
                     : p < 3.75f ? 1
                                 : 1 - Mathf.InverseLerp(3.75f, 4.83f, p);
        if (mode == "cloud")
            r.anchoredPosition = origin + amplitude * Mathf.Sin(t * Mathf.PI / 5 + phase);
        if (mode == "fan")
            r.localRotation = Quaternion.Euler(
                0, 0, 8.2f * Mathf.Sin(t * Mathf.PI * 1.2f) + .7f * Mathf.Sin(t * Mathf.PI * 2.4f));
        if (mode == "paper")
            r.localRotation = Quaternion.Euler(0, 0, 1.5f * Mathf.Sin(t * Mathf.PI * .4f + phase));
        if (mode == "hop")
            r.anchoredPosition =
                origin + Vector2.up * Mathf.Max(0, Mathf.Sin((t - phase) * Mathf.PI * 2 / 3.33f)) * 13;
        if (mode == "feed" || mode == "imprint")
        {
            r.anchoredPosition = origin + new Vector2(95, 165) * (1 - feed);
            GetComponent<Image>().enabled = feed > .02f && (mode != "imprint" || p >= 2.82f);
        }
        if (mode == "stamp")
            r.anchoredPosition =
                origin + Vector2.down * (p >= 2.49f && p < 3.1f
                                             ? Mathf.Sin(Mathf.InverseLerp(2.49f, 3.1f, p) * Mathf.PI) * 55
                                             : 0);
        if (sprites != null)
        {
            int index = 0;
            if (name.StartsWith("Upper_Greeter"))
            {
                float a = t % 5;
                float[] keys = { .8f, 1.08f, 1.36f, 1.64f, 1.92f, 2.17f };
                int[] seq = { 1, 2, 3, 2, 1, 0 };
                for (int i = 0; i < keys.Length; i++)
                    if (a >= keys[i])
                        index = seq[i];
            }
            else if (name.StartsWith("Upper_Reader"))
            {
                float a = t % 5;
                index = a < 3.55f ? 0 : a < 3.86f ? 1 : a < 4.15f ? 2 : a < 4.46f ? 3 : 0;
            }
            else
            {
                index = (int)(t * 8) % 4;
                if (name.StartsWith("Crane"))
                    r.anchoredPosition = origin + Vector2.left * (t % 10) * 116;
                else
                    r.anchoredPosition = origin + Vector2.right * (t % 10) * 116;
            }
            GetComponent<Image>().sprite = sprites[index];
        }
    }

    private void OnDestroy()
    {
        if (sprites != null)
            foreach (var s in sprites)
                Destroy(s);
    }
}
