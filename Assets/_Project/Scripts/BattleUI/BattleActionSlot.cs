using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace RewriteRules.BattleUI
{
    // 行动键只负责按压、禁用和转发技能 ID，是否可用由战斗控制器决定。
    public sealed class BattleActionSlot : MonoBehaviour,
                                           IPointerDownHandler,
                                           IPointerUpHandler,
                                           IPointerExitHandler
    {
        public Button button;
        public Image face;
        public Text label;
        public RectTransform faceRect;
        public Sprite normal, pressed, disabled;
        [SerializeField]
        string skillId;
        [SerializeField]
        bool available = true;
        bool busy, held;
        Vector2 rest = new Vector2(7, -11);
        System.Action<string> dispatch;
        public string SkillId
        {
            get {
                return skillId;
            }
        }

        private void Awake()
        {
            rest = new Vector2(7, -11);
            button.onClick.AddListener(Click);
            Refresh();
        }

        private void Click()
        {
            if (available && !busy && !string.IsNullOrEmpty(skillId))
                dispatch?.Invoke(skillId);
        }

        public void Bind(string id, string title, bool enabled, System.Action<string> callback)
        {
            skillId = id;
            label.text = title;
            available = enabled;
            dispatch = callback;
            held = false;
            Refresh();
        }

        public void SetBusy(bool value)
        {
            busy = value;
            held = false;
            Refresh();
        }

        private void Refresh()
        {
            bool enabled = available && !busy && !string.IsNullOrEmpty(skillId);
            button.interactable = enabled;
            face.sprite = !enabled ? disabled : held ? pressed : normal;
            faceRect.anchoredPosition = rest + (held && enabled ? Vector2.down * 4 : Vector2.zero);
        }

        public void OnPointerDown(PointerEventData e)
        {
            held = button.interactable;
            Refresh();
        }

        public void OnPointerUp(PointerEventData e)
        {
            held = false;
            Refresh();
        }

        public void OnPointerExit(PointerEventData e)
        {
            held = false;
            Refresh();
        }

        private void OnDisable()
        {
            held = false;
            if (faceRect)
                faceRect.anchoredPosition = rest;
        }
    }
}
