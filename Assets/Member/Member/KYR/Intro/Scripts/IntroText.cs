using UnityEngine;
using UnityEngine.UI;

namespace KYR
{
    [RequireComponent(typeof(Text))]
    public sealed class IntroText : BaseMeshEffect
    {
        [SerializeField] private float letterSpacing = 20f;

        private int visibleCount = int.MaxValue;

        public void Show(string content, TextAnchor alignment)
        {
            Text label = (Text)graphic;
            label.text = content;
            label.alignment = alignment;
            SetVisibleCount(0);
        }

        public void SetVisibleCount(int count)
        {
            if (visibleCount == count) return;
            visibleCount = count;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;

            Text label = (Text)graphic;
            float centering = label.alignment is TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter ? 0.5f : 0f;
            string content = label.text;
            UIVertex vertex = default;
            int firstVertex = 0;
            int lineStart = 0;

            while (lineStart < content.Length)
            {
                int lineEnd = content.IndexOf('\n', lineStart);
                if (lineEnd < 0) lineEnd = content.Length;
                float lineOffset = -(lineEnd - lineStart - 1) * letterSpacing * centering;

                for (int i = lineStart; i < lineEnd; i++)
                {
                    if (char.IsWhiteSpace(content[i])) continue;
                    if (firstVertex + 4 > mesh.currentVertCount) return;

                    for (int corner = 0; corner < 4; corner++)
                    {
                        mesh.PopulateUIVertex(ref vertex, firstVertex + corner);
                        vertex.position.x += lineOffset + (i - lineStart) * letterSpacing;
                        if (i >= visibleCount) vertex.color.a = 0;
                        mesh.SetUIVertex(vertex, firstVertex + corner);
                    }
                    firstVertex += 4;
                }
                lineStart = lineEnd + 1;
            }
        }
    }
}
