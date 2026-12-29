using System.Collections.Generic;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class AttackRangeIndicatorModule : MonoBehaviour, IModule
    {
        [SerializeField] private Color _color = Color.red;
        [SerializeField, Range(0f, 1f)] private float _opacity = 0.35f;
        [SerializeField, Min(0f)] private float _revealDuration = 0.25f;
        [SerializeField] private AnimationCurve _easing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private string _sortingLayer = "Default";
        [SerializeField] private int _sortingOrder = 5;

        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private readonly List<Vector2> _starts = new List<Vector2>();
        private readonly List<Vector2> _ends = new List<Vector2>();
        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private Transform _owner;
        private Material _material;
        private float _elapsed;
        public int VisibleCount { get; private set; }

        public void Initialize(ModuleOwner owner) => _owner = owner.transform;

        public void Show(Vector2 start, IReadOnlyList<Vector2> targets, float width)
        {
            Hide();
            if (!isActiveAndEnabled || targets == null || targets.Count == 0)
                return;
            if (_material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    Debug.LogError("Attack range indicator requires a transparent sprite shader.", this);
                    return;
                }
                _material = new Material(shader);
            }
            while (_lines.Count < targets.Count)
            {
                var visual = new GameObject("Attack Range " + _lines.Count);
                visual.transform.SetParent(transform, false);
                var line = visual.AddComponent<LineRenderer>();
                line.sharedMaterial = _material;
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.numCapVertices = 0;
                line.alignment = LineAlignment.View;
                _lines.Add(line);
                _starts.Add(Vector2.zero);
                _ends.Add(Vector2.zero);
            }
            VisibleCount = targets.Count;
            _elapsed = 0f;
            for (int i = 0; i < VisibleCount; i++)
            {
                _starts[i] = start;
                _ends[i] = targets[i];
                LineRenderer line = _lines[i];
                line.startWidth = line.endWidth = Mathf.Max(0.001f, width);
                line.sortingLayerName = _sortingLayer;
                line.sortingOrder = _sortingOrder;
                line.enabled = true;
            }
            Render();
        }

        /// <summary>Retarget without restarting the reveal animation.</summary>
        public void SetRay(int index, Vector2 start, Vector2 target)
        {
            if (index < 0 || index >= VisibleCount)
                return;
            _starts[index] = start;
            _ends[index] = target;
            Render();
        }

        public Vector2 ClipToWall(Vector2 start, Vector2 direction, float length, LayerMask walls)
        {
            direction.Normalize();
            float distance = Mathf.Max(0f, length);
            var filter = new ContactFilter2D();
            filter.SetLayerMask(walls);
            filter.useTriggers = false;
            _hits.Clear();
            Physics2D.Raycast(start, direction, filter, _hits, distance);
            foreach (RaycastHit2D hit in _hits)
                if (hit.collider != null && (_owner == null || !hit.collider.transform.IsChildOf(_owner)))
                    distance = Mathf.Min(distance, hit.distance);
            return start + direction * distance;
        }

        private void Update() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (VisibleCount == 0)
                return;
            _elapsed += Mathf.Max(0f, deltaTime);
            Render();
        }

        private void Render()
        {
            float time = _revealDuration <= 0f ? 1f : Mathf.Clamp01(_elapsed / _revealDuration);
            float progress = time <= 0f ? 0f : time >= 1f ? 1f :
                Mathf.Clamp01(_easing != null ? _easing.Evaluate(time) : time);
            Color color = _color;
            color.a *= _opacity * progress;
            float z = _owner != null ? _owner.position.z : transform.position.z;
            for (int i = 0; i < VisibleCount; i++)
            {
                Vector2 end = Vector2.Lerp(_starts[i], _ends[i], progress);
                _lines[i].SetPosition(0, new Vector3(_starts[i].x, _starts[i].y, z));
                _lines[i].SetPosition(1, new Vector3(end.x, end.y, z));
                _lines[i].startColor = _lines[i].endColor = color;
            }
        }

        public void Hide()
        {
            VisibleCount = 0;
            foreach (LineRenderer line in _lines)
                if (line != null)
                    line.enabled = false;
        }

        private void OnDisable() => Hide();

        private void OnDestroy()
        {
            if (_material == null)
                return;
            if (Application.isPlaying)
                Destroy(_material);
            else
                DestroyImmediate(_material);
        }
    }
}
