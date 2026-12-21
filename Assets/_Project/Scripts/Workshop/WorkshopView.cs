using System;
using UnityEngine;

namespace RewriteRules.Workshop
{
    // Canvas 和槽位保存在 CreateRules 场景中。此处只负责布局和打开拼装界面。
    [ExecuteAlways]
    public sealed class WorkshopView : MonoBehaviour
    {
        [SerializeField] private RectTransform stage, safe, world;
        [SerializeField] private FourTypeAssembler assembler;

        public void Open(Action<Recipe> accepted)
        {
            if (!assembler)
                throw new InvalidOperationException("Workshop scene UI references are missing");

            gameObject.SetActive(true);
            assembler.ResetRun(accepted);
        }

        private void LateUpdate()
        {
            if (!safe || !stage || !world)
                return;

            stage.localScale = Vector3.one * PortraitLayout.FitSafeArea(safe);
            world.anchorMin = world.anchorMax = world.pivot = new Vector2(.5f, .5f);
            world.anchoredPosition = Vector2.zero;
            PortraitLayout.FillBackground(world, ((RectTransform)transform).rect);
        }
    }
}
