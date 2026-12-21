using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    // 只播放已结算的生命变化。飘字结束不影响角色的实际生命。
    public sealed class BattleHpFloat : MonoBehaviour
    {
        public Text label;
        public CanvasGroup group;
        float age;
        Vector2 origin;

        public void Show(int delta)
        {
            age = 0;
            origin = ((RectTransform)transform).anchoredPosition;
            label.text = (delta > 0 ? "+" : "−") + Mathf.Abs(delta);
            label.color = delta > 0 ? new Color32(63, 134, 69, 255) : new Color32(175, 48, 40, 255);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            ((RectTransform)transform).anchoredPosition = origin + Vector2.up * (age * 65);
            group.alpha = 1 - Mathf.Clamp01((age - .45f) / .55f);
            if (age >= 1)
                Destroy(gameObject);
        }
    }
}
