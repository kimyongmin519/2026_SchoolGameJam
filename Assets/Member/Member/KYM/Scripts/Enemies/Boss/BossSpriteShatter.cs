using System;
using System.Collections.Generic;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    public sealed class BossSpriteShatter : MonoBehaviour
    {
        [SerializeField] private Material _material;
        [SerializeField, Min(1)] private int _fragmentPixels = 4;
        [SerializeField, Min(0.01f)] private float _duration = 1.1f;
        [SerializeField, Min(0f)] private float _spread = 1.5f;
        [SerializeField, Range(0f, 0.95f)] private float _fadeStart = 0.15f;

        private struct Vertex
        {
            public Vector2 Position;
            public Vector2 UV;
            public Vertex(Vector2 position, Vector2 uv) { Position = position; UV = uv; }
        }

        private sealed class Fragment
        {
            public Transform Transform;
            public Mesh Mesh;
            public MeshRenderer Renderer;
            public Vector3 Start;
            public Vector3 Offset;
            public float Spin;
        }

        private readonly List<Fragment> _fragments = new List<Fragment>();
        private MaterialPropertyBlock _properties;
        private SpriteRenderer _source;
        private bool _sourceWasEnabled;
        private GameObject _root;
        private Color _color;
        private float _elapsed;
        private bool _playing;
        public event Action Completed;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
        }

        public void Play(SpriteRenderer source, Material material)
        {
            _material = material;
            Play(source);
        }

        public void Play(SpriteRenderer source)
        {
            Cancel();
            _source = source;
            _sourceWasEnabled = source != null && source.enabled;
            _elapsed = 0f;
            _playing = true;
            if (source == null || source.sprite == null || _material == null)
            {
                Finish();
                return;
            }

            _color = source.color;
            _root = new GameObject("Death Sprite Fragments");
            _root.transform.SetParent(source.transform, false);
            BuildFragments(source);
            source.enabled = false;
        }

        private void BuildFragments(SpriteRenderer source)
        {
            Sprite sprite = source.sprite;
            Vector2[] positions = sprite.vertices;
            Vector2[] uv = sprite.uv;
            ushort[] triangles = sprite.triangles;
            Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = Vector2.Scale(positions[i], new Vector2(source.flipX ? -1f : 1f, source.flipY ? -1f : 1f));
                minimum = Vector2.Min(minimum, positions[i]);
                maximum = Vector2.Max(maximum, positions[i]);
            }
            // Bound the number of pieces even for large sprites.
            float cell = Mathf.Max(_fragmentPixels / sprite.pixelsPerUnit,
                Mathf.Max(maximum.x - minimum.x, maximum.y - minimum.y) / 24f);
            for (float y = minimum.y; y < maximum.y; y += cell)
            for (float x = minimum.x; x < maximum.x; x += cell)
            {
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                var indices = new List<int>();
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    var polygon = new List<Vertex>();
                    for (int v = 0; v < 3; v++)
                    {
                        int index = triangles[t + v];
                        polygon.Add(new Vertex(positions[index], uv[index]));
                    }
                    polygon = Clip(polygon, 0, x, true);
                    polygon = Clip(polygon, 0, x + cell, false);
                    polygon = Clip(polygon, 1, y, true);
                    polygon = Clip(polygon, 1, y + cell, false);
                    int first = vertices.Count;
                    foreach (Vertex vertex in polygon)
                    {
                        vertices.Add(vertex.Position);
                        uvs.Add(vertex.UV);
                    }
                    for (int v = 1; v + 1 < polygon.Count; v++)
                    {
                        indices.Add(first);
                        indices.Add(first + v);
                        indices.Add(first + v + 1);
                    }
                }
                if (indices.Count == 0)
                    continue;
                Vector3 center = new Vector3(x + cell * 0.5f, y + cell * 0.5f);
                for (int v = 0; v < vertices.Count; v++)
                    vertices[v] -= center;
                var mesh = new Mesh { name = "Boss Sprite Fragment" };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                var colors = new List<Color>(vertices.Count);
                for (int v = 0; v < vertices.Count; v++)
                    colors.Add(Color.white);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                var piece = new GameObject("Sprite Fragment", typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(_root.transform, false);
                piece.transform.localPosition = center;
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = piece.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder + 1;
                _properties.Clear();
                _properties.SetTexture("_BaseMap", sprite.texture);
                _properties.SetColor("_BaseColor", _color);
                renderer.SetPropertyBlock(_properties);
                Vector2 direction = ((Vector2)center - (minimum + maximum) * 0.5f).normalized;
                if (direction.sqrMagnitude < 0.001f)
                    direction = UnityEngine.Random.insideUnitCircle.normalized;
                _fragments.Add(new Fragment
                {
                    Transform = piece.transform, Mesh = mesh, Renderer = renderer, Start = center,
                    Offset = direction * (_spread * UnityEngine.Random.Range(0.5f, 1f)),
                    Spin = UnityEngine.Random.Range(-120f, 120f)
                });
            }
        }

        private static List<Vertex> Clip(List<Vertex> polygon, int axis, float edge, bool keepGreater)
        {
            var result = new List<Vertex>();
            if (polygon.Count == 0)
                return result;
            Vertex previous = polygon[polygon.Count - 1];
            bool previousInside = keepGreater ? previous.Position[axis] >= edge : previous.Position[axis] <= edge;
            foreach (Vertex current in polygon)
            {
                bool inside = keepGreater ? current.Position[axis] >= edge : current.Position[axis] <= edge;
                if (inside != previousInside)
                {
                    float blend = (edge - previous.Position[axis]) / (current.Position[axis] - previous.Position[axis]);
                    result.Add(new Vertex(Vector2.Lerp(previous.Position, current.Position, blend),
                        Vector2.Lerp(previous.UV, current.UV, blend)));
                }
                if (inside)
                    result.Add(current);
                previous = current;
                previousInside = inside;
            }
            return result;
        }

        private void Update()
        {
            if (!_playing)
                return;
            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            float movement = 1f - Mathf.Pow(1f - progress, 3f);
            Color color = _color;
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_fadeStart, 1f, progress));
            foreach (Fragment fragment in _fragments)
            {
                fragment.Transform.localPosition = fragment.Start + fragment.Offset * movement;
                fragment.Transform.localRotation = Quaternion.Euler(0f, 0f, fragment.Spin * movement);
                fragment.Transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, progress);
                fragment.Renderer.GetPropertyBlock(_properties);
                _properties.SetColor("_BaseColor", color);
                fragment.Renderer.SetPropertyBlock(_properties);
            }
            if (progress >= 1f)
                Finish();
        }

        private void Finish()
        {
            _playing = false;
            ClearFragments();
            Completed?.Invoke();
        }

        public void Cancel()
        {
            _playing = false;
            ClearFragments();
            if (_source != null)
                _source.enabled = _sourceWasEnabled;
            _source = null;
        }

        private void ClearFragments()
        {
            foreach (Fragment fragment in _fragments)
                if (fragment.Mesh != null)
                    Destroy(fragment.Mesh);
            _fragments.Clear();
            if (_root != null)
                Destroy(_root);
            _root = null;
        }

        private void OnDisable() => Cancel();
    }
}
