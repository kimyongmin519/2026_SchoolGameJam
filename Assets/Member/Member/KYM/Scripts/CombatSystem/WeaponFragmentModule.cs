using System.Collections.Generic;
using GGMLib.ModuleSystems;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class WeaponFragmentModule : MonoBehaviour, IModule
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [Tooltip("Assign the KYM/Weapon Fragments material. Kept as an asset for player builds.")]
        [SerializeField] private Material _fragmentMaterial;
        [SerializeField, Range(2, 16)] private int _columns = 8;
        [SerializeField, Range(2, 16)] private int _rows = 8;
        [SerializeField, Min(0f)] private float _scatterDistance = 0.45f;
        [SerializeField, Range(0f, 180f)] private float _rotation = 65f;

        private FragmentMesh _outgoing;
        private FragmentMesh _incoming;
        private readonly Dictionary<(Sprite, bool), FragmentMesh> _cache = new();
        private static readonly ProfilerMarker BuildMarker = new("WeaponFragments.Build");
        private static readonly ProfilerMarker TransitionMarker = new("WeaponFragments.BeginTransition");
        private bool _wasForceRenderingOff;
        private bool _transitioning;

        public void Initialize(ModuleOwner owner)
        {
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_spriteRenderer != null && _fragmentMaterial != null)
                Prewarm(_spriteRenderer.sprite);
        }

        // Call during loading for weapons that have not been displayed yet.
        public void Prewarm(WeaponDataSO data)
        {
            if (data != null)
                Prewarm(data.Sprite);
        }

        private void Prewarm(Sprite sprite)
        {
            if (_transitioning || sprite == null || _spriteRenderer == null || _fragmentMaterial == null)
                return;
            GetFragments(sprite, false);
            GetFragments(sprite, true);
        }

        private FragmentMesh GetFragments(Sprite sprite, bool incoming)
        {
            var key = (sprite, incoming);
            int columns = Mathf.Clamp(_columns, 2, 16);
            int rows = Mathf.Clamp(_rows, 2, 16);
            if (_cache.TryGetValue(key, out FragmentMesh fragments))
            {
                if (fragments.Matches(columns, rows, _spriteRenderer.flipX, _spriteRenderer.flipY))
                    return fragments;
                fragments.Dispose();
            }
            using (BuildMarker.Auto())
                fragments = new FragmentMesh(_spriteRenderer, sprite, _fragmentMaterial, columns, rows);
            _cache[key] = fragments;
            return fragments;
        }

        public void Show(WeaponDataSO data)
        {
            ClearFragments();
            if (_spriteRenderer == null || data == null)
                return;

            _spriteRenderer.sprite = data.Sprite;
            _spriteRenderer.color = data.Color;
        }

        public bool BeginTransition(WeaponDataSO target)
        {
            using var marker = TransitionMarker.Auto();
            ClearFragments();
            if (_spriteRenderer == null || _fragmentMaterial == null ||
                _spriteRenderer.drawMode != SpriteDrawMode.Simple ||
                _spriteRenderer.maskInteraction != SpriteMaskInteraction.None)
            {
                Debug.LogWarning("Weapon fragments need a Simple SpriteRenderer without a SpriteMask, and a fragment material. Applying the weapon immediately.", this);
                return false;
            }

            if (_spriteRenderer.sprite != null)
            {
                _outgoing = GetFragments(_spriteRenderer.sprite, false);
                _outgoing.Activate(_spriteRenderer.color, _fragmentMaterial);
            }
            _incoming = GetFragments(target.Sprite, true);
            _incoming.Activate(target.Color, _fragmentMaterial);
            _wasForceRenderingOff = _spriteRenderer.forceRenderingOff;
            _spriteRenderer.forceRenderingOff = true;
            _transitioning = true;
            SetProgress(0f);
            return true;
        }

        public void SetProgress(float progress)
        {
            float t = Mathf.Clamp01(progress);
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.5f, t));
            // Both shapes share a cloud of fragment centers during the texture handoff.
            float start = 1f - Mathf.InverseLerp(0f, 0.25f, t);
            float outgoingSpread = 1f - start * start * start;
            float incomingSpread = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
            float size = _incoming == null ? 1f : _incoming.Size;
            if (_outgoing != null)
                size = Mathf.Max(size, _outgoing.Size);
            _outgoing?.Update(outgoingSpread, _wasForceRenderingOff ? 0f : 1f - blend, size, _scatterDistance, _rotation);
            _incoming?.Update(incomingSpread, _wasForceRenderingOff ? 0f : blend, size, _scatterDistance, _rotation);
        }

        private void ClearFragments()
        {
            _outgoing?.Hide();
            _incoming?.Hide();
            _outgoing = null;
            _incoming = null;
            if (_transitioning && _spriteRenderer != null)
                _spriteRenderer.forceRenderingOff = _wasForceRenderingOff;
            _transitioning = false;
        }

        private void OnDestroy()
        {
            ClearFragments();
            foreach (FragmentMesh fragments in _cache.Values)
                fragments.Dispose();
            _cache.Clear();
        }

        private struct ClipVertex
        {
            public Vector2 Position;
            public Vector2 UV;

            public ClipVertex(Vector2 position, Vector2 uv)
            {
                Position = position;
                UV = uv;
            }
        }

        private sealed class FragmentMesh
        {
            private readonly struct Fragment
            {
                public readonly int Start;
                public readonly int End;
                public readonly Vector2 Center;
                public readonly Vector2 Cloud;
                public readonly float Spin;

                public Fragment(int start, int end, Vector2 center, Vector2 cloud, float spin)
                {
                    Start = start;
                    End = end;
                    Center = center;
                    Cloud = cloud;
                    Spin = spin;
                }
            }

            private readonly GameObject _object;
            private readonly Mesh _mesh;
            private readonly Vector3[] _rest;
            private readonly Vector3[] _vertices;
            private readonly Fragment[] _fragments;
            private readonly Color[] _colors;
            private Color _color;
            private readonly MeshRenderer _renderer;
            private readonly SpriteRenderer _source;
            private readonly Sprite _sprite;
            private readonly MaterialPropertyBlock _properties = new();
            private readonly int _columns;
            private readonly int _rows;
            private readonly bool _flipX;
            private readonly bool _flipY;
            private readonly float _centerRadius;
            private readonly float _fragmentRadius;
            private float _lastAlpha = float.NaN;
            private float _lastSpread = float.NaN;
            private float _lastSize = float.NaN;
            private float _lastDistance = float.NaN;
            private float _lastRotation = float.NaN;

            public float Size { get; }

            public FragmentMesh(SpriteRenderer source, Sprite sprite,
                Material material, int columns, int rows)
            {
                _source = source;
                _sprite = sprite;
                _columns = columns;
                _rows = rows;
                _flipX = source.flipX;
                _flipY = source.flipY;
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                var fragments = new List<Fragment>(columns * rows);
                Vector2[] positions = sprite.vertices;
                Vector2[] spriteUVs = sprite.uv;
                ushort[] indices = sprite.triangles;
                Vector2 min = sprite.bounds.min;
                Vector2 extent = sprite.bounds.size;
                Size = Mathf.Max(extent.x, extent.y);
                var polygon = new List<ClipVertex>(8);
                var scratch = new List<ClipVertex>(8);
                var triangleMin = new Vector2[indices.Length / 3];
                var triangleMax = new Vector2[indices.Length / 3];
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector2 a = positions[indices[i]];
                    Vector2 b = positions[indices[i + 1]];
                    Vector2 c = positions[indices[i + 2]];
                    triangleMin[i / 3] = Vector2.Min(a, Vector2.Min(b, c));
                    triangleMax[i / 3] = Vector2.Max(a, Vector2.Max(b, c));
                }

                for (int y = 0; y < rows; y++)
                {
                    for (int x = 0; x < columns; x++)
                    {
                        Vector2 cellMin = min + Vector2.Scale(extent, new Vector2((float)x / columns, (float)y / rows));
                        Vector2 cellMax = min + Vector2.Scale(extent, new Vector2((float)(x + 1) / columns, (float)(y + 1) / rows));
                        Vector2 center = Flip((cellMin + cellMax) * 0.5f, source);
                        int cell = y * columns + x;
                        float angle = Hash(cell, 1) * Mathf.PI * 2f;
                        Vector2 cloud = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Lerp(0.35f, 1f, Hash(cell, 2));
                        float spin = Mathf.Lerp(-1f, 1f, Hash(cell, 3));
                        int fragmentStart = vertices.Count;

                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            Vector2 aabbMin = triangleMin[i / 3];
                            Vector2 aabbMax = triangleMax[i / 3];
                            if (aabbMax.x <= cellMin.x || aabbMin.x >= cellMax.x ||
                                aabbMax.y <= cellMin.y || aabbMin.y >= cellMax.y)
                                continue;
                            polygon.Clear();
                            for (int j = 0; j < 3; j++)
                            {
                                int index = indices[i + j];
                                polygon.Add(new ClipVertex(positions[index], spriteUVs[index]));
                            }
                            Clip(polygon, scratch, 0, cellMin.x, true);
                            Clip(polygon, scratch, 0, cellMax.x, false);
                            Clip(polygon, scratch, 1, cellMin.y, true);
                            Clip(polygon, scratch, 1, cellMax.y, false);
                            if (polygon.Count < 3)
                                continue;

                            int start = vertices.Count;
                            foreach (ClipVertex vertex in polygon)
                            {
                                vertices.Add(Flip(vertex.Position, source));
                                uvs.Add(vertex.UV);
                            }
                            for (int j = 1; j < polygon.Count - 1; j++)
                            {
                                triangles.Add(start);
                                triangles.Add(start + j);
                                triangles.Add(start + j + 1);
                            }
                        }
                        if (vertices.Count > fragmentStart)
                            fragments.Add(new Fragment(fragmentStart, vertices.Count, center, cloud, spin));
                    }
                }

                _rest = vertices.ToArray();
                _vertices = new Vector3[_rest.Length];
                _fragments = fragments.ToArray();
                _colors = new Color[_rest.Length];
                foreach (Fragment fragment in _fragments)
                    _centerRadius = Mathf.Max(_centerRadius, fragment.Center.magnitude);
                _fragmentRadius = new Vector2(extent.x / columns, extent.y / rows).magnitude * 0.5f;
                _mesh = new Mesh { name = "Weapon fragments", indexFormat = IndexFormat.UInt32 };
                _mesh.MarkDynamic();
                _mesh.vertices = _rest;
                _mesh.uv = uvs.ToArray();
                _mesh.triangles = triangles.ToArray();
                _object = new GameObject("Weapon fragments", typeof(MeshFilter), typeof(MeshRenderer));
                _object.layer = source.gameObject.layer;
                _object.transform.SetParent(source.transform, false);
                _object.GetComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = _object.GetComponent<MeshRenderer>();
                _renderer.sharedMaterial = material;
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
                Hide();
            }

            public bool Matches(int columns, int rows, bool flipX, bool flipY)
            {
                return _columns == columns && _rows == rows && _flipX == flipX && _flipY == flipY;
            }

            public void Activate(Color color, Material material)
            {
                _color = color;
                _lastAlpha = float.NaN;
                _object.layer = _source.gameObject.layer;
                _renderer.sharedMaterial = material;
                _properties.SetTexture("_MainTex", _sprite.texture);
                _renderer.SetPropertyBlock(_properties);
                _renderer.enabled = false;
                _object.SetActive(true);
            }

            public void Hide()
            {
                _object.SetActive(false);
            }

            public void Update(float spread, float alpha, float size, float distance, float rotation)
            {
                _renderer.sortingLayerID = _source.sortingLayerID;
                _renderer.sortingOrder = _source.sortingOrder;
                _renderer.enabled = alpha > 0f && _source.enabled;
                if (!_renderer.enabled)
                    return;

                if (spread != _lastSpread || size != _lastSize || distance != _lastDistance || rotation != _lastRotation)
                {
                    float cloudRadius = size * 0.5f + distance;
                    foreach (Fragment fragment in _fragments)
                    {
                        Vector2 center = fragment.Center;
                        Vector2 destination = Vector2.LerpUnclamped(center, fragment.Cloud * cloudRadius, spread);
                        float angle = fragment.Spin * rotation * spread * Mathf.Deg2Rad;
                        float cos = Mathf.Cos(angle);
                        float sin = Mathf.Sin(angle);
                        for (int i = fragment.Start; i < fragment.End; i++)
                        {
                            Vector2 offset = (Vector2)_rest[i] - center;
                            _vertices[i] = destination + new Vector2(offset.x * cos - offset.y * sin, offset.x * sin + offset.y * cos);
                        }
                    }
                    _mesh.vertices = _vertices;
                    if (size != _lastSize || distance != _lastDistance)
                    {
                        float diameter = 2f * (Mathf.Max(_centerRadius, cloudRadius) + _fragmentRadius);
                        _mesh.bounds = new Bounds(Vector3.zero, new Vector3(diameter, diameter, 0.01f));
                    }
                    _lastSpread = spread;
                    _lastSize = size;
                    _lastDistance = distance;
                    _lastRotation = rotation;
                }
                if (alpha != _lastAlpha)
                {
                    Color color = new Color(_color.r, _color.g, _color.b, _color.a * alpha);
                    for (int i = 0; i < _colors.Length; i++)
                        _colors[i] = color;
                    _mesh.colors = _colors;
                    _lastAlpha = alpha;
                }
            }

            public void Dispose()
            {
                if (_object != null)
                    _object.SetActive(false);
                if (Application.isPlaying)
                {
                    Object.Destroy(_object);
                    Object.Destroy(_mesh);
                }
                else
                {
                    Object.DestroyImmediate(_object);
                    Object.DestroyImmediate(_mesh);
                }
            }

            private static Vector2 Flip(Vector2 value, SpriteRenderer source)
            {
                return new Vector2(source.flipX ? -value.x : value.x, source.flipY ? -value.y : value.y);
            }

            private static float Hash(int cell, int salt)
            {
                uint value = unchecked((uint)(cell * 747796405 + salt * 289133645));
                value = (value ^ (value >> 16)) * 2246822519u;
                value = (value ^ (value >> 13)) * 3266489917u;
                return (value ^ (value >> 16)) / (float)uint.MaxValue;
            }

            // Clip each original sprite triangle, retaining interpolated atlas UVs.
            private static void Clip(List<ClipVertex> polygon, List<ClipVertex> scratch,
                int axis, float boundary, bool keepGreater)
            {
                scratch.Clear();
                if (polygon.Count == 0)
                    return;
                ClipVertex previous = polygon[polygon.Count - 1];
                bool previousInside = keepGreater ? previous.Position[axis] >= boundary : previous.Position[axis] <= boundary;
                foreach (ClipVertex current in polygon)
                {
                    bool inside = keepGreater ? current.Position[axis] >= boundary : current.Position[axis] <= boundary;
                    if (inside != previousInside)
                    {
                        float t = (boundary - previous.Position[axis]) / (current.Position[axis] - previous.Position[axis]);
                        scratch.Add(new ClipVertex(Vector2.LerpUnclamped(previous.Position, current.Position, t),
                            Vector2.LerpUnclamped(previous.UV, current.UV, t)));
                    }
                    if (inside)
                        scratch.Add(current);
                    previous = current;
                    previousInside = inside;
                }
                polygon.Clear();
                polygon.AddRange(scratch);
            }
        }
    }
}
