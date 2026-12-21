using UnityEngine;
namespace RewriteRules.BattleUI {
[ExecuteAlways]public sealed class BattleHudLayout:MonoBehaviour {
 public RectTransform safe,stage;
        private void LateUpdate()
        {
            if (safe && stage)
                stage.localScale = Vector3.one * PortraitLayout.FitSafeArea(safe);
        }
}}
