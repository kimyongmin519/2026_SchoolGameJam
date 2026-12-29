using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI
{
    // Shapes the solid uGUI Images used by the settings sheet and its controls.
    [RequireComponent(typeof(Image))]
    public sealed class PixelPanelEffect : BaseMeshEffect
    {
        private enum CornerEdges { Both, Top, Bottom }

        [SerializeField] private CornerEdges cornerEdges;
        [SerializeField] private Outline outline;
        [SerializeField] private float step;
        [SerializeField] private float rim;

        public void ConfigureAllCorners(float cornerStep, float borderWidth)
        {
            Configure(CornerEdges.Both, cornerStep, borderWidth);
        }

        public void ConfigureTopCorners(float cornerStep)
        {
            Configure(CornerEdges.Top, cornerStep, 0f);
        }

        private void Configure(CornerEdges edges, float cornerStep, float borderWidth)
        {
            cornerEdges = edges;
            step = cornerStep;
            rim = borderWidth;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || step <= 0f) return;
            Rect rect = ((RectTransform)transform).rect;
            vertices.Clear();
            if (rim > 0f)
            {
                Color border = outline ? outline.effectColor : new Color32(20, 20, 20, 255);
                DrawSteppedRect(vertices, rect, step, border);
                rect = Rect.MinMaxRect(rect.xMin + rim, rect.yMin + rim, rect.xMax - rim, rect.yMax - rim);
            }
            DrawSteppedRect(vertices, rect, step, graphic.color);
        }

        private void DrawSteppedRect(VertexHelper mesh, Rect rect, float step, Color32 color)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            step = Mathf.Min(step, Mathf.Min(rect.width, rect.height) / 5f);
            bool top = cornerEdges != CornerEdges.Bottom;
            bool bottom = cornerEdges != CornerEdges.Top;
            AddBox(mesh, rect.xMin, rect.yMin + (bottom ? 2f * step : 0f),
                rect.xMax, rect.yMax - (top ? 2f * step : 0f), color);
            for (int i = 0; i < 2; i++)
            {
                float inset = (2 - i) * step;
                if (bottom) AddBox(mesh, rect.xMin + inset, rect.yMin + i * step,
                    rect.xMax - inset, rect.yMin + (i + 1) * step, color);
                if (top) AddBox(mesh, rect.xMin + inset, rect.yMax - (i + 1) * step,
                    rect.xMax - inset, rect.yMax - i * step, color);
            }
        }

        private static void AddBox(VertexHelper mesh, float left, float bottom, float right, float top, Color32 color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
