using System;
using System.Collections.Generic;
using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public class PunchBarrageModule : MonoBehaviour, IModule
    {
        [Tooltip("Player Visual (+Y forward). If empty, finds the wielder's PlayerRenderer.")]
        [SerializeField] private Transform _aimTransform;
        [SerializeField] private Material _trailMaterial;
        [SerializeField, Min(0f)] private float _windup = 0.12f;
        [SerializeField, Min(0.005f)] private float _punchInterval = 0.03f;
        [Tooltip("Fists emitted over each Punch Interval, staggered evenly for a continuous stream.")]
        [SerializeField, Range(1, 12)] private int _punchesPerInterval = 6;
        [SerializeField, Min(0.04f)] private float _punchDuration = 0.25f;
        [SerializeField, Min(0.1f)] private float _reach = 2.1f;
        [SerializeField, Min(0.01f)] private float _diameter = 0.32f;
        [SerializeField, Min(0f)] private float _spread = 0.55f;
        [Tooltip("Extra outward bend for the mirrored left/right punches, in world units.")]
        [SerializeField, Min(0f)] private float _arcWidth = 0.9f;
        [Tooltip("Half-width of the fan where punches reach the forward target.")]
        [SerializeField, Min(0f)] private float _targetSpread = 0.5f;
        [SerializeField, Min(0.01f)] private float _trailDuration = 0.16f;
        [SerializeField, Min(0.001f)] private float _trailWidth = 0.07f;
        [SerializeField] private LayerMask _hitLayers = Physics2D.DefaultRaycastLayers;

        private sealed class Punch
        {
            public Transform Transform;
            public SpriteRenderer Sprite;
            public TrailRenderer Trail;
            public float Age;
            public float Side;
            public float Lane;
            public float Variation;
            public bool Active;
            public float Alpha;
            public readonly HashSet<Collider2D> HitTargets = new HashSet<Collider2D>();
        }

        private readonly List<Punch> _pool = new List<Punch>();
        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private readonly List<Collider2D> _overlaps = new List<Collider2D>();
        private Weapon _weapon;
        private PlayerRenderer _wielder;
        private Transform _ownerRoot;
        private GameObject _poolRoot;
        private ContactFilter2D _hitFilter;
        private bool _held;
        private float _untilNextPunch;
        private int _sequence;
        private SpriteRenderer _restingWeaponSprite;
        private bool _wasWeaponHidden;
        private bool _restingVisualsHidden;
        private OverlapDamageCaster _damageCaster;
        private float _untilNextDamage;

        private float SpawnInterval => Mathf.Max(0.005f, _punchInterval) / Mathf.Clamp(_punchesPerInterval, 1, 12);

        public bool IsUsingSkill => _held;
        // Visual contact notification. Actual damage uses the weapon's independent overlap cadence.
        public event Action<Collider2D> PunchHit;

        public void Initialize(ModuleOwner owner)
        {
            // Player ModuleOwner also scans descendants. Only the weapon owns this module.
            if (!(owner is Weapon weapon))
                return;

            _weapon = weapon;
            _damageCaster = weapon.GetComponent<OverlapDamageCaster>();
            _restingWeaponSprite = weapon.GetComponent<SpriteRenderer>();
            _wielder = weapon.GetComponentInParent<PlayerRenderer>();
            if (_aimTransform == null)
                _aimTransform = _wielder != null ? _wielder.transform : weapon.transform;
            _ownerRoot = _wielder != null ? _wielder.GetComponentInParent<PlayerController>()?.transform : null;
            if (_ownerRoot == null)
                _ownerRoot = weapon.transform.root;
            _hitFilter = new ContactFilter2D();
            _hitFilter.SetLayerMask(_hitLayers);
            _hitFilter.useTriggers = true;
            PreparePool();
        }

        private bool CanUse()
        {
            return isActiveAndEnabled && _weapon != null && _weapon.isActiveAndEnabled &&
                !_weapon.IsChanging && _weapon.CurrentWeapon != null &&
                _weapon.CurrentWeapon.SkillType == WeaponSkillType.PunchBarrage &&
                _weapon.CurrentWeapon.Sprite != null && _pool.Count > 0 &&
                (_wielder == null || !_wielder.IsPlayingAnimation);
        }

        public void SetHeld(bool held)
        {
            held &= CanUse();
            if (_held == held)
                return;

            _held = held;
            SetRestingVisualsHidden(held);
            if (held)
            {
                _sequence = 0;
                _untilNextPunch = Mathf.Max(0f, _windup);
                _untilNextDamage = Mathf.Max(0f, _windup);
            }
            else
                _damageCaster?.CancelAttack();
        }

        private void SetRestingVisualsHidden(bool hidden)
        {
            if (_restingVisualsHidden == hidden)
                return;

            if (_wielder != null)
                _wielder.SetHandsHidden(hidden);
            if (_restingWeaponSprite != null)
            {
                if (hidden)
                    _wasWeaponHidden = _restingWeaponSprite.forceRenderingOff;
                _restingWeaponSprite.forceRenderingOff = hidden || _wasWeaponHidden;
            }
            _restingVisualsHidden = hidden;
        }

        private void PreparePool()
        {
            if (_poolRoot != null || _trailMaterial == null)
                return;

            // World-space container avoids stretching trails with a scaled/rotating hand transform.
            _poolRoot = new GameObject("Pooled fist punches");
            _poolRoot.transform.SetParent(_ownerRoot, false);
            _poolRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, Mathf.Abs(_ownerRoot.lossyScale.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(_ownerRoot.lossyScale.y)), 1f);
            int count = Mathf.Clamp(Mathf.CeilToInt((_punchDuration + _trailDuration) /
                SpawnInterval) + 2, 4, 512);
            var source = _weapon.GetComponent<SpriteRenderer>();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Punch {i + 1}", typeof(SpriteRenderer), typeof(TrailRenderer));
                go.layer = gameObject.layer;
                go.transform.SetParent(_poolRoot.transform, false);
                var sprite = go.GetComponent<SpriteRenderer>();
                sprite.sharedMaterial = source != null ? source.sharedMaterial : _trailMaterial;
                sprite.sortingLayerID = source != null ? source.sortingLayerID : 0;
                sprite.sortingOrder = (source != null ? source.sortingOrder : 0) + 2;
                var trail = go.GetComponent<TrailRenderer>();
                trail.sharedMaterial = _trailMaterial;
                trail.sortingLayerID = sprite.sortingLayerID;
                trail.sortingOrder = sprite.sortingOrder - 1;
                trail.time = Mathf.Max(0.01f, _trailDuration);
                trail.minVertexDistance = 0.015f;
                trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                trail.widthMultiplier = Mathf.Max(0.001f, _trailWidth);
                trail.startColor = new Color(1f, 1f, 1f, 0.8f);
                trail.endColor = new Color(1f, 1f, 1f, 0f);
                trail.numCapVertices = 4;
                trail.numCornerVertices = 3;
                trail.alignment = LineAlignment.View;
                trail.textureMode = LineTextureMode.Stretch;
                trail.autodestruct = false;
                trail.emitting = false;
                go.SetActive(false);
                _pool.Add(new Punch { Transform = go.transform, Sprite = sprite, Trail = trail });
            }
        }

        private void LateUpdate()
        {
            Tick(Time.deltaTime);
        }

        private void Tick(float deltaTime)
        {
            if (_held && !CanUse())
                SetHeld(false);
            if (_held && deltaTime > 0f)
            {
                _untilNextDamage -= deltaTime;
                if (_untilNextDamage <= 0f)
                {
                    float damageInterval = _weapon.CurrentWeapon.RushDamageInterval;
                    _damageCaster?.BeginAttack();
                    _damageCaster?.Cast();
                    // Do not pile up burst damage after a long frame or pause.
                    _untilNextDamage = damageInterval;
                }
                if (!CanUse())
                    SetHeld(false);
            }
            if (_held && deltaTime > 0f)
            {
                _untilNextPunch -= deltaTime;
                // Carry the remainder to preserve cadence across different frame rates.
                int spawned = 0;
                while (_untilNextPunch <= 0f && spawned++ < _pool.Count)
                {
                    SpawnPunch(-_untilNextPunch - deltaTime);
                    _untilNextPunch += SpawnInterval;
                }
                if (_untilNextPunch <= 0f)
                    _untilNextPunch = 0f;
            }

            foreach (Punch punch in _pool)
            {
                if (!punch.Active)
                    continue;
                Vector3 previous = punch.Transform.position;
                float previousAge = punch.Age;
                punch.Age += deltaTime;
                float t = Mathf.Clamp01(punch.Age / Mathf.Max(0.04f, _punchDuration));
                // Sweep through the end of the outward stroke even on a slow frame.
                if (previousAge < _punchDuration * 0.7f && CanUse())
                    CheckHits(punch, previous, GetPosition(punch, Mathf.Min(t, 0.7f)));
                if (t < 1f)
                {
                    punch.Transform.position = GetPosition(punch, t);
                    Color color = punch.Sprite.color;
                    color.a = punch.Alpha * (1f - Mathf.InverseLerp(0.62f, 1f, t));
                    punch.Sprite.color = color;
                }
                else
                {
                    punch.Sprite.enabled = false;
                    punch.Trail.emitting = false;
                    if (punch.Age >= _punchDuration + _trailDuration)
                    {
                        punch.Active = false;
                        punch.Transform.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void SpawnPunch(float overdue)
        {
            foreach (Punch punch in _pool)
            {
                if (punch.Active)
                    continue;
                punch.Active = true;
                punch.Age = overdue;
                punch.Side = (_sequence & 1) == 0 ? -1f : 1f;
                // Each left/right pair shares a lane so variation cannot bias one side.
                punch.Lane = Mathf.Sin((_sequence / 2) * 2.399963f);
                punch.Variation = Mathf.Sin((_sequence / 2) * 5.137f + 1.7f);
                _sequence++;
                punch.HitTargets.Clear();
                punch.Sprite.sprite = _weapon.CurrentWeapon.Sprite;
                punch.Sprite.color = _weapon.CurrentWeapon.Color;
                punch.Alpha = punch.Sprite.color.a;
                punch.Sprite.enabled = true;
                float scale = _diameter * Mathf.Lerp(0.85f, 1.15f, (punch.Variation + 1f) * 0.5f) /
                    Mathf.Max(0.001f, punch.Sprite.sprite.bounds.size.x);
                punch.Transform.localScale = Vector3.one * scale;
                punch.Transform.rotation = Quaternion.identity;
                punch.Transform.position = GetPosition(punch, 0f);
                punch.Transform.gameObject.SetActive(true);
                punch.Trail.Clear();
                punch.Trail.emitting = true;
                _overlaps.Clear();
                Physics2D.OverlapCircle(punch.Transform.position, _diameter * 0.5f, _hitFilter, _overlaps);
                foreach (Collider2D target in _overlaps)
                    ReportHit(punch, target);
                break;
            }
        }

        private Vector3 GetPosition(Punch punch, float t)
        {
            float outward = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.7f, t));
            float retract = Mathf.InverseLerp(0.7f, 1f, t);
            float lane = (punch.Lane + 1f) * 0.5f;
            float variation = (punch.Variation + 1f) * 0.5f;
            var start = new Vector3(punch.Side * _spread * Mathf.Lerp(0.75f, 1.25f, variation),
                0.15f + punch.Lane * 0.25f, 0f);
            var control = new Vector3(punch.Side * (_spread + _arcWidth * Mathf.Lerp(0.55f, 1.3f, lane)),
                _reach * Mathf.Lerp(0.25f, 0.65f, variation), 0f);
            var end = new Vector3(punch.Side * (0.1f + _targetSpread * variation),
                _reach * Mathf.Lerp(0.85f, 1.15f, lane), 0f);
            // Mirrored curves sweep in from both hands toward the same forward target.
            float inverse = 1f - outward;
            Vector3 position = inverse * inverse * start + 2f * inverse * outward * control +
                outward * outward * end;
            position.y -= retract * 0.3f;
            // Use orientation without inheriting sprite/hand scale.
            return _aimTransform.position + _aimTransform.rotation * position;
        }

        private void CheckHits(Punch punch, Vector2 previous, Vector2 current)
        {
            Vector2 delta = current - previous;
            _hits.Clear();
            Physics2D.CircleCast(previous, _diameter * 0.5f, delta.normalized,
                _hitFilter, _hits, delta.magnitude);
            foreach (RaycastHit2D hit in _hits)
                ReportHit(punch, hit.collider);
        }

        private void ReportHit(Punch punch, Collider2D target)
        {
            if (target == null || target.transform.IsChildOf(_ownerRoot) || !punch.HitTargets.Add(target))
                return;
            PunchHit?.Invoke(target);
        }

        private void OnDisable()
        {
            _held = false;
            _damageCaster?.CancelAttack();
            SetRestingVisualsHidden(false);
            foreach (Punch punch in _pool)
            {
                punch.Active = false;
                if (punch.Transform == null)
                    continue;
                punch.Trail.emitting = false;
                punch.Trail.Clear();
                punch.Transform.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_poolRoot != null)
            {
                if (Application.isPlaying)
                    Destroy(_poolRoot);
                else
                    DestroyImmediate(_poolRoot);
            }
        }
    }
}
