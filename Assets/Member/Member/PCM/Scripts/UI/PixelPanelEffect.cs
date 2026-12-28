using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI
{
    // Shapes the solid uGUI Images used by the settings sheet and its controls.
    [RequireComponent(typeof(Image))]
    public sealed class PixelPanelEffect : BaseMeshEffect
    {
        private Outline outline;
        private float step;
        private float rim;

        public static void Apply(Image image, float cornerStep, float outlineWidth)
        {
            if (!image) return;
            var effect = image.GetComponent<PixelPanelEffect>();
            if (!effect) effect = image.gameObject.AddComponent<PixelPanelEffect>();
            effect.step = cornerStep;
            effect.rim = outlineWidth;
            effect.outline = image.GetComponent<Outline>();
            if (effect.outline) effect.outline.enabled = false;
            image.SetVerticesDirty();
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

        private static void DrawSteppedRect(VertexHelper mesh, Rect rect, float step, Color32 color)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            step = Mathf.Min(step, Mathf.Min(rect.width, rect.height) / 5f);
            AddBox(mesh, rect.xMin, rect.yMin + 2f * step, rect.xMax, rect.yMax - 2f * step, color);
            for (int i = 0; i < 2; i++)
            {
                float inset = (2 - i) * step;
                AddBox(mesh, rect.xMin + inset, rect.yMin + i * step,
                    rect.xMax - inset, rect.yMin + (i + 1) * step, color);
                AddBox(mesh, rect.xMin + inset, rect.yMax - (i + 1) * step,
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
