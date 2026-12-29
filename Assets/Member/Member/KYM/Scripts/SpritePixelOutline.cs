using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.Graphics
{
    /// <summary>Add to the same object as any Simple SpriteRenderer; keeps its original material.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpritePixelOutline : MonoBehaviour
    {
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private Color _outlineColor = Color.black;
        [SerializeField, Range(0, 8)] private int _outlineWidth = 1;

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int UVRect = Shader.PropertyToID("_UVRect");
        private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidth = Shader.PropertyToID("_OutlineWidth");
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");

        private SpriteRenderer _source;
        private GameObject _visual;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private MaterialPropertyBlock _properties;
        private Sprite _lastSprite;
        private int _lastWidth = -1;
        private Vector4 _uvRect;

        public Color OutlineColorValue
        {
            get => _outlineColor;
            set => _outlineColor = value;
        }

        public int Width
        {
            get => _outlineWidth;
            set => _outlineWidth = Mathf.Clamp(value, 0, 8);
        }

        private void OnEnable()
        {
            _source = GetComponent<SpriteRenderer>();
            _properties = new MaterialPropertyBlock();
            _visual = new GameObject("Pixel Outline (Generated)");
            _visual.hideFlags = HideFlags.HideAndDontSave;
            _visual.transform.SetParent(transform, false);
            _mesh = new Mesh { name = "Pixel Outline Quad", hideFlags = HideFlags.HideAndDontSave };
            _visual.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _visual.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _lastSprite = null;
            _lastWidth = -1;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (_renderer == null)
                return;

            Sprite sprite = _source.sprite;
            bool visible = _source.enabled && !_source.forceRenderingOff && sprite != null &&
                _outlineMaterial != null && _outlineWidth > 0 && _source.drawMode == SpriteDrawMode.Simple;
            _renderer.enabled = visible;
            if (!visible)
                return;

            if (sprite != _lastSprite || _outlineWidth != _lastWidth)
            {
                if (!RebuildMesh(sprite))
                {
                    _renderer.enabled = false;
                    return;
                }
                _lastSprite = sprite;
                _lastWidth = _outlineWidth;
            }

            _visual.layer = gameObject.layer;
            _visual.transform.localScale = new Vector3(_source.flipX ? -1 : 1, _source.flipY ? -1 : 1, 1);
            _renderer.sortingLayerID = _source.sortingLayerID;
            _renderer.sortingOrder = _source.sortingOrder;
            _renderer.sharedMaterial = _outlineMaterial;
            _properties.SetTexture(MainTex, sprite.texture);
            _properties.SetVector(UVRect, _uvRect);
            _properties.SetColor(OutlineColor, _outlineColor);
            _properties.SetFloat(OutlineWidth, _outlineWidth);
            _properties.SetFloat(Opacity, _source.color.a);
            _renderer.SetPropertyBlock(_properties);
        }

        private bool RebuildMesh(Sprite sprite)
        {
            // Fit UV = origin + localX * axisU + localY * axisV. This also handles atlas rotation.
            Vector2[] vertices = sprite.vertices;
            Vector2[] uvs = sprite.uv;
            if (vertices.Length < 3)
                return false;
            Vector2 edge = vertices[1] - vertices[0];
            int third = 2;
            float determinant = 0;
            for (; third < vertices.Length; third++)
            {
                Vector2 other = vertices[third] - vertices[0];
                determinant = edge.x * other.y - edge.y * other.x;
                if (Mathf.Abs(determinant) > 0.00000001f)
                    break;
            }
            if (third == vertices.Length)
                return false;

            Vector2 secondEdge = vertices[third] - vertices[0];
            Vector2 uvEdge = uvs[1] - uvs[0];
            Vector2 secondUVEdge = uvs[third] - uvs[0];
            Vector2 axisU = (uvEdge * secondEdge.y - secondUVEdge * edge.y) / determinant;
            Vector2 axisV = (secondUVEdge * edge.x - uvEdge * secondEdge.x) / determinant;
            Vector2 origin = uvs[0] - axisU * vertices[0].x - axisV * vertices[0].y;

            Vector2 minUV = uvs[0];
            Vector2 maxUV = uvs[0];
            foreach (Vector2 uv in uvs)
            {
                minUV = Vector2.Min(minUV, uv);
                maxUV = Vector2.Max(maxUV, uv);
            }
            _uvRect = new Vector4(minUV.x, minUV.y, maxUV.x, maxUV.y);

            // An independent quad avoids clipping at Full Rect and Tight sprite mesh boundaries.
            float padding = _outlineWidth / sprite.pixelsPerUnit;
            Vector3 min = sprite.bounds.min - new Vector3(padding, padding, 0);
            Vector3 max = sprite.bounds.max + new Vector3(padding, padding, 0);
            Vector3[] quad =
            {
                new Vector3(min.x, min.y, 0), new Vector3(min.x, max.y, 0),
                new Vector3(max.x, max.y, 0), new Vector3(max.x, min.y, 0)
            };
            Vector2[] quadUVs = new Vector2[4];
            for (int i = 0; i < quad.Length; i++)
                quadUVs[i] = origin + axisU * quad[i].x + axisV * quad[i].y;

            _mesh.Clear();
            _mesh.vertices = quad;
            _mesh.uv = quadUVs;
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _mesh.RecalculateBounds();
            return true;
        }

        private void OnDisable()
        {
            if (_visual != null)
                _visual.SetActive(false);
            Release(_visual);
            Release(_mesh);
            _visual = null;
            _renderer = null;
            _mesh = null;
        }

        private static void Release(Object value)
        {
            if (value == null)
                return;
            if (Application.isPlaying)
                Destroy(value);
            else
                DestroyImmediate(value);
        }
    }
}
