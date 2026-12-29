using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.Enemies.Bosses
{
    /// <summary>Slides an undistorted arm through a world-space cut, including its pixel outline.</summary>
    public sealed class BossClapArmVisual : MonoBehaviour
    {
        private MeshRenderer _armRenderer;
        private Mesh _armMesh;
        private MaterialPropertyBlock _armProperties;
        private Bounds _spriteBounds;
        private float _worldScale;
        private BoxCollider2D _blocker;
        private bool _hasVisibleWidth;

        public static BossClapArmVisual Create(Transform parent, Sprite sprite, float worldScale,
            string sortingLayer, int order, Material material, int outlinePixels = 1, bool blocksPlayer = false)
        {
            if (sprite == null || material == null)
                return null;
            var instance = new GameObject("Clap Arm " + sprite.name);
            instance.transform.SetParent(parent, false);
            var visual = instance.AddComponent<BossClapArmVisual>();
            visual._spriteBounds = sprite.bounds;
            visual._worldScale = Mathf.Max(0.01f, worldScale);
            visual._armRenderer = instance.AddComponent<MeshRenderer>();
            visual._armRenderer.enabled = false;
            visual._armRenderer.sharedMaterial = material;
            visual._armRenderer.sortingLayerName = sortingLayer;
            visual._armRenderer.sortingOrder = order;
            visual._armRenderer.shadowCastingMode = ShadowCastingMode.Off;
            visual._armRenderer.receiveShadows = false;
            visual._armRenderer.lightProbeUsage = LightProbeUsage.Off;
            visual._armRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            visual._armProperties = new MaterialPropertyBlock();
            visual._armProperties.SetTexture("_MainTex", sprite.texture);
            visual._armProperties.SetVector("_MainTex_TexelSize", new Vector4(
                1f / sprite.texture.width, 1f / sprite.texture.height, sprite.texture.width, sprite.texture.height));
            visual._armProperties.SetColor("_OutlineColor", Color.black);
            visual._armProperties.SetFloat("_OutlineWidth", Mathf.Clamp(outlinePixels, 0, 8));
            visual.BuildMesh(sprite, outlinePixels);
            if (blocksPlayer)
            {
                instance.layer = LayerMask.NameToLayer("Ignore Raycast");
                var body = instance.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                visual._blocker = instance.AddComponent<BoxCollider2D>();
                visual._blocker.enabled = false;
                int playerMask = LayerMask.GetMask("Player");
                visual._blocker.includeLayers = playerMask;
                visual._blocker.excludeLayers = ~playerMask;
            }
            return visual;
        }

        private void BuildMesh(Sprite sprite, int outlinePixels)
        {
            Vector2[] points = sprite.vertices;
            Vector2[] uvs = sprite.uv;
            if (points.Length < 3)
                return;
            Vector2 edge = points[1] - points[0];
            int third = 2;
            float determinant = 0f;
            for (; third < points.Length; third++)
            {
                Vector2 other = points[third] - points[0];
                determinant = edge.x * other.y - edge.y * other.x;
                if (Mathf.Abs(determinant) > 0.00000001f)
                    break;
            }
            if (third == points.Length)
                return;
            Vector2 secondEdge = points[third] - points[0];
            Vector2 uvEdge = uvs[1] - uvs[0];
            Vector2 secondUVEdge = uvs[third] - uvs[0];
            Vector2 axisU = (uvEdge * secondEdge.y - secondUVEdge * edge.y) / determinant;
            Vector2 axisV = (secondUVEdge * edge.x - uvEdge * secondEdge.x) / determinant;
            Vector2 origin = uvs[0] - axisU * points[0].x - axisV * points[0].y;
            Vector2 minUV = uvs[0];
            Vector2 maxUV = uvs[0];
            foreach (Vector2 uv in uvs)
            {
                minUV = Vector2.Min(minUV, uv);
                maxUV = Vector2.Max(maxUV, uv);
            }
            _armProperties.SetVector("_UVRect", new Vector4(minUV.x, minUV.y, maxUV.x, maxUV.y));
            float padding = Mathf.Clamp(outlinePixels, 0, 8) / sprite.pixelsPerUnit;
            Vector3 min = _spriteBounds.min - new Vector3(padding, padding, 0f);
            Vector3 max = _spriteBounds.max + new Vector3(padding, padding, 0f);
            var quad = new[]
            {
                new Vector3(min.x, min.y), new Vector3(min.x, max.y),
                new Vector3(max.x, max.y), new Vector3(max.x, min.y)
            };
            var quadUVs = new Vector2[4];
            for (int i = 0; i < quad.Length; i++)
                quadUVs[i] = origin + axisU * quad[i].x + axisV * quad[i].y;
            _armMesh = new Mesh { name = "Clipped Clap Arm" };
            _armMesh.vertices = quad;
            _armMesh.uv = quadUVs;
            _armMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _armMesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = _armMesh;
        }

        public void PlaceHand(Vector2 handPosition, bool handAtRight, float clipMinX, float clipMaxX, float worldZ)
        {
            Vector3 scale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(_worldScale / SafeScale(scale.x),
                _worldScale / SafeScale(scale.y), 1f / SafeScale(scale.z));
            transform.rotation = Quaternion.identity;
            float edge = handAtRight ? _spriteBounds.max.x : _spriteBounds.min.x;
            transform.position = new Vector3(handPosition.x - edge * _worldScale,
                handPosition.y - _spriteBounds.center.y * _worldScale, worldZ);
            _armProperties.SetVector("_ClipXRange", new Vector4(clipMinX, clipMaxX, 0f, 0f));
            _armRenderer.SetPropertyBlock(_armProperties);
            if (_blocker != null)
            {
                float left = Mathf.Max(_spriteBounds.min.x, (clipMinX - transform.position.x) / _worldScale);
                float right = Mathf.Min(_spriteBounds.max.x, (clipMaxX - transform.position.x) / _worldScale);
                _hasVisibleWidth = right > left;
                if (_hasVisibleWidth)
                {
                    _blocker.offset = new Vector2((left + right) * 0.5f, _spriteBounds.center.y);
                    _blocker.size = new Vector2(right - left, _spriteBounds.size.y);
                }
            }
        }

        private static float SafeScale(float value) => Mathf.Abs(value) < 0.0001f ? 0.0001f : value;

        public void SetVisible(bool visible)
        {
            if (_armRenderer != null)
                _armRenderer.enabled = visible && _armMesh != null;
            if (_blocker != null)
                _blocker.enabled = visible && _armRenderer.enabled && _hasVisibleWidth;
        }

        private void OnDestroy()
        {
            if (_armMesh != null)
                Destroy(_armMesh);
        }
    }
}
