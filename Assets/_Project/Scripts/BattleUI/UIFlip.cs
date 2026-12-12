using UnityEngine;
using UnityEngine.UI;

namespace RewriteRules.BattleUI
{
    // 只镜像当前 Image 的绘制网格，保持布局、缩放、子物体和动画关键帧不变。
    // BaseMeshEffect 在编辑模式下也会收到网格重建通知，切换精灵时自动应用同一朝向。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    [AddComponentMenu("UI/Effects/UI Flip")]
    public sealed class UIFlip : BaseMeshEffect
    {
        // 水平开关。默认关闭，沿用图集原始朝向。
        [SerializeField, Tooltip("左右镜像当前图片，不影响子物体和缩放。")]
        bool flipX;

        // 垂直开关。可与水平开关同时使用。
        [SerializeField, Tooltip("上下镜像当前图片，不影响子物体和缩放。")]
        bool flipY;

        // 运行时调整左右朝向，只有值变化时才请求重绘。
        public bool FlipX
        {
            get => flipX;
            set { if (flipX == value) return; flipX = value; graphic.SetVerticesDirty(); }
        }

        // 运行时调整上下朝向，与水平开关独立。
        public bool FlipY
        {
            get => flipY;
            set { if (flipY == value) return; flipY = value; graphic.SetVerticesDirty(); }
        }

        // 将每个顶点绕图片矩形的中心线反射。保留原始 UV，兼容图集中的不同切片和透明留白。
        // 每次从 Image 新生成的顶点开始计算，反复切换动画帧不会累积翻转。
        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || (!flipX && !flipY)) return;

            // 使用像素对齐后的矩形中心，避免非居中轴心导致翻转后位置偏移。
            Vector2 center = graphic.GetPixelAdjustedRect().center;
            UIVertex vertex = default;
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                if (flipX) vertex.position.x = 2f * center.x - vertex.position.x;
                if (flipY) vertex.position.y = 2f * center.y - vertex.position.y;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
