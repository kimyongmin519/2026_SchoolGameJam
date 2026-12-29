using System.Collections.Generic;
using GGMLib.ModuleSystems;
using KYM.Players;
using Member.Member.KYM.Scripts.Agents;
using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextWeaponModule))]
    public sealed class WordSwingMeshTrail : MonoBehaviour, IModule
    {
        [SerializeField] private Color _color = new Color(0.72f, 0.9f, 1f, 0.35f);
        [SerializeField, Min(0.05f)] private float _lifetime = 0.16f;
        [SerializeField, Min(0.01f)] private float _minimumSampleDistance = 0.035f;
        [SerializeField, Min(0.01f)] private float _pixelSize = 0.08f;
        [SerializeField, Range(2, 12)] private int _taperSteps = 6;
        [SerializeField, Min(0)] private int _sortingOrderOffset = -1;

        private readonly List<Vector3> _grips = new List<Vector3>(64);
        private readonly List<Vector3> _tips = new List<Vector3>(64);
        private readonly List<Vector3> _lowEdges = new List<Vector3>(64);
        private readonly List<Vector3> _highEdges = new List<Vector3>(64);
        private readonly List<float> _birthTimes = new List<float>(64);
        private TextWeaponModule _weapon;
        private PlayerRenderer _renderer;
        private AgentTrigger _events;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Material _material;
        private Transform _trailSource;
        private float _sourceHalfLength;
        private float _sourceHalfWidth;
        private Vector3 _lastTip;
        private bool _active;
        private bool _initialized;

        public int SampleCount => _tips.Count;
        public bool IsEmitting => _active;

        public void Initialize(ModuleOwner owner)
        {
            if (_initialized)
                return;
            _initialized = true;
            _weapon = GetComponent<TextWeaponModule>();
            _renderer = _weapon.GetComponentInParent<PlayerRenderer>();
            if (_renderer != null)
                _events = _renderer.GetComponent<AgentTrigger>();
            CreateMeshRenderer();
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void Start()
        {
            if (!_initialized)
                Initialize(GetComponentInParent<ModuleOwner>());
        }

        private void OnEnable()
        {
            if (_initialized)
                Subscribe();
        }

        private void Subscribe()
        {
            if (_weapon == null || _renderer == null || _events == null)
                return;
            _events.OnTrailStartEvent -= Begin;
            _events.OnTrailStartEvent += Begin;
            _events.OnTrailEndEvent -= Finish;
            _events.OnTrailEndEvent += Finish;
        }

        private void Unsubscribe()
        {
            if (_events != null)
            {
                _events.OnTrailStartEvent -= Begin;
                _events.OnTrailEndEvent -= Finish;
            }
        }

        private void CreateMeshRenderer()
        {
            if (_meshRenderer != null)
                return;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ??
                            Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("Word swing trail needs a transparent sprite shader.", this);
                enabled = false;
                return;
            }
            var visual = new GameObject("Word Swing Mesh Trail", typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(transform, false);
            var source = new GameObject("Word Trail Length Source");
            _trailSource = source.transform;
            _mesh = new Mesh { name = "Word Swing Trail Mesh" };
            _mesh.MarkDynamic();
            visual.GetComponent<MeshFilter>().sharedMesh = _mesh;
            _meshRenderer = visual.GetComponent<MeshRenderer>();
            _material = new Material(shader) { name = "Word Swing Trail Material" };
            _meshRenderer.sharedMaterial = _material;
            _meshRenderer.sortingLayerName = "Default";
            _meshRenderer.sortingOrder = 4;
            _meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
            _meshRenderer.enabled = false;
        }

        private void Begin()
        {
            if (!isActiveAndEnabled || _meshRenderer == null || _weapon == null || _weapon.IsUnarmed)
                return;
            Clear();
            _active = true;
            _meshRenderer.enabled = true;
            UpdateTrailSource();
            AddSample();
        }

        private void UpdateTrailSource()
        {
            Transform visual = _weapon.GetComponentInChildren<TextMesh>().transform;
            Bounds bounds = _weapon.GetComponentInChildren<MeshRenderer>().localBounds;
            _sourceHalfLength = bounds.extents.x * Mathf.Abs(visual.lossyScale.x);
            _sourceHalfWidth = bounds.extents.y * Mathf.Abs(visual.lossyScale.y);
            _trailSource.SetPositionAndRotation(visual.TransformPoint(bounds.center), visual.rotation);
        }

        private void LateUpdate()
        {
            if (_meshRenderer == null || _weapon == null || _renderer == null)
                return;
            _meshRenderer.sortingLayerID = _renderer.GetComponentInChildren<SpriteRenderer>() != null
                ? _renderer.GetComponentInChildren<SpriteRenderer>().sortingLayerID
                : SortingLayer.NameToID("Default");
            _meshRenderer.sortingOrder = 5 + _sortingOrderOffset;
            if (_active && _weapon.IsAttacking && _renderer.IsPlayingAnimation && Time.timeScale > 0f)
            {
                UpdateTrailSource();
                Vector3 tip = _trailSource.TransformPoint(_sourceHalfLength, 0f, 0f);
                if ((tip - _lastTip).sqrMagnitude >= _minimumSampleDistance * _minimumSampleDistance)
                    AddSample();
            }
            TrimExpired();
            RebuildMesh();
        }

        private void AddSample()
        {
            Vector3 grip = _trailSource.TransformPoint(-_sourceHalfLength, 0f, 0f);
            Vector3 tip = _trailSource.TransformPoint(_sourceHalfLength, 0f, 0f);
            Vector3 center = _trailSource.position;
            Vector3 side = _trailSource.up * _sourceHalfWidth;
            _grips.Add(grip);
            _tips.Add(tip);
            _lowEdges.Add(center - side);
            _highEdges.Add(center + side);
            _birthTimes.Add(Time.time);
            _lastTip = tip;
        }

        private void TrimExpired()
        {
            int expired = 0;
            float oldest = Time.time - Mathf.Max(0.05f, _lifetime);
            while (expired < _birthTimes.Count && _birthTimes[expired] < oldest)
                expired++;
            if (expired == 0)
                return;
            _grips.RemoveRange(0, expired);
            _tips.RemoveRange(0, expired);
            _lowEdges.RemoveRange(0, expired);
            _highEdges.RemoveRange(0, expired);
            _birthTimes.RemoveRange(0, expired);
        }

        private void RebuildMesh()
        {
            if (_mesh == null)
                return;
            int count = _tips.Count;
            if (count < 2)
            {
                _mesh.Clear();
                if (!_active && count == 0)
                    _meshRenderer.enabled = false;
                return;
            }

            var vertices = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[(count - 1) * 6];
            Vector3 normal = _renderer != null ? _renderer.transform.forward : Vector3.forward;
            // The helper object spans the word, so its half length defines the trail's widest point.
            float maxHalfWidth = Mathf.Max(0.025f, _sourceHalfLength);
            for (int i = 0; i < count; i++)
            {
                int vertex = i * 2;
                Vector3 center = (_grips[i] + _tips[i]) * 0.5f;
                Vector3 tangent = i == 0 ? (_grips[1] + _tips[1] - _grips[0] - _tips[0])
                    : i == count - 1 ? (_grips[i] + _tips[i] - _grips[i - 1] - _tips[i - 1])
                    : (_grips[i + 1] + _tips[i + 1] - _grips[i - 1] - _tips[i - 1]);
                if (tangent.sqrMagnitude < 0.000001f)
                    tangent = _tips[i] - _grips[i];
                Vector3 side = Vector3.Cross(normal, tangent.normalized).normalized;
                float tailTaper = Mathf.Floor(Mathf.SmoothStep(0f, 1f, i / (float)(count - 1)) * _taperSteps) /
                                  Mathf.Max(1, _taperSteps);
                side *= maxHalfWidth * tailTaper;
                vertices[vertex] = ToTrailLocal(center - side);
                vertices[vertex + 1] = ToTrailLocal(center + side);
                float age = Mathf.Clamp01((Time.time - _birthTimes[i]) / Mathf.Max(0.05f, _lifetime));
                Color color = _color;
                color.a *= Mathf.Round(Mathf.Lerp(0.15f, 1f, 1f - age) * 4f) / 4f;
                colors[vertex] = colors[vertex + 1] = color;
                if (i >= count - 1)
                    continue;
                int triangle = i * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 2;
                triangles[triangle + 3] = vertex + 1;
                triangles[triangle + 4] = vertex + 3;
                triangles[triangle + 5] = vertex + 2;
            }
            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.colors = colors;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();
        }

        private Vector3 ToTrailLocal(Vector3 worldPosition)
        {
            float pixelSize = Mathf.Max(0.01f, _pixelSize);
            worldPosition.x = Mathf.Round(worldPosition.x / pixelSize) * pixelSize;
            worldPosition.y = Mathf.Round(worldPosition.y / pixelSize) * pixelSize;
            return transform.InverseTransformPoint(worldPosition);
        }

        private void Finish()
        {
            _active = false;
        }

        public void Clear()
        {
            _active = false;
            _grips.Clear();
            _tips.Clear();
            _lowEdges.Clear();
            _highEdges.Clear();
            _birthTimes.Clear();
            if (_mesh != null)
                _mesh.Clear();
            if (_meshRenderer != null)
                _meshRenderer.enabled = false;
        }

        private void OnDisable()
        {
            Unsubscribe();
            Clear();
        }

        private void OnDestroy()
        {
            if (_trailSource != null)
            {
                if (Application.isPlaying)
                    Destroy(_trailSource.gameObject);
                else
                    DestroyImmediate(_trailSource.gameObject);
            }
            if (_mesh != null)
            {
                if (Application.isPlaying)
                    Destroy(_mesh);
                else
                    DestroyImmediate(_mesh);
            }
            if (_material != null)
            {
                if (Application.isPlaying)
                    Destroy(_material);
                else
                    DestroyImmediate(_material);
            }
        }
    }
}
