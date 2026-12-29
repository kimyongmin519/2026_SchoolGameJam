using UnityEngine;
using UnityEngine.UI;

namespace KYR
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IntroRing : MaskableGraphic
    {
        private const int Segments = 48;

        [SerializeField, Min(1f)] private float thickness = 6f;
        [SerializeField, Range(0f, 1f)] private float emptyAlpha = 0.2f;
        [SerializeField, Range(0f, 1f)] private float fill;

        public void SetFill(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(fill, value)) return;
            fill = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color empty = color;
            empty.a *= emptyAlpha;
            AddArc(mesh, fill, 1f, empty);
            AddArc(mesh, 0f, fill, color);
        }

        private void AddArc(VertexHelper mesh, float from, float to, Color tint)
        {
            if (to <= from) return;

            Rect rect = rectTransform.rect;
            float outer = Mathf.Min(rect.width, rect.height) * 0.5f;
            float inner = Mathf.Max(0f, outer - thickness);
            int steps = Mathf.Max(1, Mathf.CeilToInt((to - from) * Segments));
            int first = mesh.currentVertCount;

            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(from, to, (float)i / steps) * Mathf.PI * 2f;
                Vector2 direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                mesh.AddVert(rect.center + direction * inner, tint, Vector2.zero);
                mesh.AddVert(rect.center + direction * outer, tint, Vector2.zero);
                if (i == 0) continue;
                int index = first + i * 2;
                mesh.AddTriangle(index - 2, index - 1, index + 1);
                mesh.AddTriangle(index - 2, index + 1, index);
            }
        }
    }
}
