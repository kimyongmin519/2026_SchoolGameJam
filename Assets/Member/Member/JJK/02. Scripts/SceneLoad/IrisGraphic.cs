using UnityEngine;
using UnityEngine.UI;

namespace JJK.SceneLoad
{
    // 가운데에 도트 모양의 원 구멍이 뚫린 화면 가림막. 이미지나 셰이더 없이 직접 그림
    [RequireComponent(typeof(CanvasRenderer))]
    public class IrisGraphic : MaskableGraphic
    {
        [SerializeField, Min(1f), Tooltip("원 가장자리의 도트 크기")] private float dotSize = 12f;

        private float _open = 1f;

        // 0 = 완전히 닫힘, 1 = 완전히 열림
        public float Open
        {
            get => _open;
            set
            {
                _open = Mathf.Clamp01(value);
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();

            Rect rect = GetPixelAdjustedRect();
            // 완전히 열리면 화면 모서리까지 구멍에 들어감
            float radius = _open * (rect.size.magnitude * 0.5f + dotSize);

            for (float y = rect.yMin; y < rect.yMax; y += dotSize)
            {
                float top = Mathf.Min(y + dotSize, rect.yMax);
                float distance = (y + top) * 0.5f - rect.center.y;
                float half = Mathf.Sqrt(Mathf.Max(0f, radius * radius - distance * distance));
                half = Mathf.Min(Mathf.Round(half / dotSize) * dotSize, rect.width * 0.5f);

                AddQuad(mesh, rect.xMin, rect.center.x - half, y, top);
                AddQuad(mesh, rect.center.x + half, rect.xMax, y, top);
            }
        }

        private void AddQuad(VertexHelper mesh, float left, float right, float bottom, float top)
        {
            if (right <= left) return;

            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
