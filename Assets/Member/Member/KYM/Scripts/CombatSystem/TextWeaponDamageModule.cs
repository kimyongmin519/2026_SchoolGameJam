using System.Collections.Generic;
using GDH;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class TextWeaponDamageModule : MonoBehaviour, IModule
    {
        [SerializeField, Min(0f)] private float _damage = 5f;
        [SerializeField, Min(0f)] private float _knockback = 3f;
        [SerializeField] private LayerMask _damageLayers = ~0;
        [SerializeField] private bool _hitTriggers = true;
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [Header("명중 이펙트")]
        [SerializeField] private GameEventChannelSO _effectChannel;
        [SerializeField] private PoolItemSO _hitEffect;
        [SerializeField] private PoolItemSO _bossHitParticles;

        private readonly List<Collider2D> _results = new List<Collider2D>(32);
        private readonly HashSet<IDamagable> _hitTargets = new HashSet<IDamagable>();
        private readonly List<RaycastHit2D> _surfaceHits = new List<RaycastHit2D>(8);
        private Transform _ownerRoot;
        private bool _active;
        private int _version;
        private readonly List<Collider2D> _reflectionResults = new List<Collider2D>(32);
        private readonly HashSet<Projectile> _reflected = new HashSet<Projectile>();
        private bool _reflectionFeedbackPlayed;
        internal float? WordPower { private get; set; }
        public float BaseDamage => WordPower ?? _damage;
        public event System.Action ProjectileReflected;

        public void Initialize(ModuleOwner owner)
        {
            _ownerRoot = owner != null ? owner.transform : transform.root;
        }

        public void CopySettingsFrom(TextWeaponDamageModule source)
        {
            _ownerRoot = source._ownerRoot;
            _damage = source._damage;
            WordPower = source.WordPower;
            _knockback = source._knockback;
            _damageLayers = source._damageLayers;
            _hitTriggers = source._hitTriggers;
            _screenFeedbackChannel = source._screenFeedbackChannel;
            _effectChannel = source._effectChannel;
            _hitEffect = source._hitEffect;
            _bossHitParticles = source._bossHitParticles;
        }

        public bool IsOwner(Collider2D collider)
        {
            return _ownerRoot != null && collider.transform.IsChildOf(_ownerRoot);
        }

        public void BeginAttack()
        {
            _version++;
            _hitTargets.Clear();
            _reflected.Clear();
            _reflectionFeedbackPlayed = false;
            _active = true;
        }

        public void CancelAttack()
        {
            _version++;
            _active = false;
            _hitTargets.Clear();
        }

        public int Cast(Renderer textRenderer, float damageMultiplier = 1f)
        {
            if (!_active || !isActiveAndEnabled || textRenderer == null || !textRenderer.enabled || BaseDamage <= 0f)
                return 0;
            Transform visual = textRenderer.transform;
            Bounds bounds = textRenderer.localBounds;
            Vector2 center = visual.TransformPoint(bounds.center);
            Vector3 scale = visual.lossyScale;
            Vector2 size = new Vector2(Mathf.Abs(bounds.size.x * scale.x), Mathf.Abs(bounds.size.y * scale.y));
            return Cast(center, size, visual.eulerAngles.z, damageMultiplier);
        }

        public void ReflectProjectiles(Renderer visual, Vector2 direction)
        {
            Bounds bounds = visual.localBounds;
            Vector3 scale = visual.transform.lossyScale;
            ReflectProjectiles(visual.transform.TransformPoint(bounds.center),
                new Vector2(Mathf.Abs(bounds.size.x * scale.x), Mathf.Abs(bounds.size.y * scale.y)),
                visual.transform.eulerAngles.z, direction);
        }

        public void ReflectProjectiles(Vector2 center, Vector2 size, float angle, Vector2 direction)
        {
            if (!_active || !isActiveAndEnabled || Time.timeScale <= 0f)
                return;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(~0);
            filter.useTriggers = true;
            _reflectionResults.Clear();
            Physics2D.OverlapBox(center, size, angle, filter, _reflectionResults);
            bool reflectedAny = false;
            foreach (Collider2D collider in _reflectionResults)
            {
                if (collider == null || IsOwner(collider))
                    continue;
                Projectile projectile = collider.GetComponentInParent<Projectile>();
                if (projectile != null && !_reflected.Contains(projectile) &&
                    projectile.TryReflect(_ownerRoot, direction, _damageLayers))
                {
                    projectile.SetReflectedHitEffects(_effectChannel, _hitEffect, _bossHitParticles, _screenFeedbackChannel);
                    _reflected.Add(projectile);
                    reflectedAny = true;
                }
            }
            // Finish reflecting every overlapping projectile before freezing physics.
            if (reflectedAny && !_reflectionFeedbackPlayed)
            {
                _reflectionFeedbackPlayed = true;
                ProjectileReflected?.Invoke();
                if (_screenFeedbackChannel != null)
                    _screenFeedbackChannel.RaiseEvent(new ProjectileReflectedScreenFeedbackRequestedEvent());
            }
        }

        public int Cast(Vector2 center, Vector2 size, float angle, float damageMultiplier = 1f)
        {
            if (!_active || !isActiveAndEnabled || BaseDamage <= 0f || Time.timeScale <= 0f)
                return 0;
            int version = _version;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = _hitTriggers;
            _results.Clear();
            Physics2D.OverlapBox(center, size, angle, filter, _results);
            int hits = 0;
            foreach (Collider2D collider in _results)
            {
                if (!_active || version != _version || !isActiveAndEnabled)
                    break;
                if (TryHit(collider, damageMultiplier, collider != null ? collider.ClosestPoint(center) : center))
                    hits++;
            }
            return hits;
        }

        public bool TryHit(Collider2D collider, float damageMultiplier = 1f, Vector2? hitPoint = null,
            Vector2? hitNormal = null)
        {
            if (!_active || !isActiveAndEnabled || Time.timeScale <= 0f || BaseDamage <= 0f ||
                damageMultiplier <= 0f || collider == null || IsOwner(collider) ||
                (_damageLayers.value & (1 << collider.gameObject.layer)) == 0 ||
                collider.isTrigger && !_hitTriggers)
                return false;
            IDamagable target = collider.GetComponentInParent<IDamagable>();
            if (target == null)
            {
                ModuleOwner owner = collider.GetComponentInParent<ModuleOwner>();
                if (owner != null)
                    target = owner.GetComponentInChildren<IDamagable>();
                else if (collider.attachedRigidbody != null)
                    target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
            }
            if (target == null || target is Object obj && obj == null || target.IsDead)
                return false;
            if (target is Component component &&
                (!component.gameObject.activeInHierarchy || component.transform.IsChildOf(_ownerRoot)))
                return false;
            if (!_hitTargets.Add(target))
                return false;
            Vector2 direction = (Vector2)collider.bounds.center - (Vector2)transform.position;
            if (direction.sqrMagnitude < 0.0001f)
                direction = transform.right;
            Vector2 point = hitPoint ?? collider.ClosestPoint(transform.position);
            Vector3 effectPosition = new Vector3(point.x, point.y, collider.transform.position.z);
            GameEventChannelSO effectChannel = _effectChannel;
            PoolItemSO hitEffect = _hitEffect;
            GameEventChannelSO screenFeedbackChannel = _screenFeedbackChannel;
            EffectCreateEvent effectEvent = null;
            EffectCreateEvent particleEvent = null;
            if (effectChannel != null && hitEffect != null)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                var data = new EffectPlayData(effectPosition, Quaternion.Euler(0f, 0f, angle), Color.white);
                effectEvent = new EffectCreateEvent(hitEffect, data);
            }

            Vector2 surfacePoint = point;
            Vector2 surfaceNormal = hitNormal ?? Vector2.zero;
            if (surfaceNormal.sqrMagnitude < .0001f)
                surfaceNormal = FindSurfaceNormal(collider, ref surfacePoint, -direction.normalized);
            surfaceNormal.Normalize();
            var surfacePosition = new Vector3(surfacePoint.x, surfacePoint.y, effectPosition.z);

            BossActor boss = collider.GetComponentInParent<BossActor>();
            if (effectChannel != null && _bossHitParticles != null && boss != null)
            {
                float angle = Mathf.Atan2(surfaceNormal.y, surfaceNormal.x) * Mathf.Rad2Deg;
                var data = new EffectPlayData(surfacePosition, Quaternion.Euler(0f, 0f, angle), boss.HitParticleColor);
                particleEvent = new EffectCreateEvent(_bossHitParticles, data);
            }

            PlayerDamageFeedback.Apply(target, _ownerRoot, BaseDamage * damageMultiplier,
                direction.normalized * _knockback, surfacePosition, surfaceNormal);
            if (effectEvent != null && effectChannel != null)
                effectChannel.RaiseEvent(effectEvent);
            if (particleEvent != null && effectChannel != null)
                effectChannel.RaiseEvent(particleEvent);
            if (screenFeedbackChannel != null)
                screenFeedbackChannel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
            return true;
        }

        private Vector2 FindSurfaceNormal(Collider2D collider, ref Vector2 point, Vector2 outward)
        {
            // OverlapBox provides no contact normal. Cast from outside the bounds back
            // toward the hit point to recover the collider's actual outward normal.
            float reach = collider.bounds.extents.magnitude * 2f + 0.1f;
            Vector2 origin = point + outward * reach;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(1 << collider.gameObject.layer);
            filter.useTriggers = true;
            _surfaceHits.Clear();
            Physics2D.Raycast(origin, -outward, filter, _surfaceHits, reach * 2f);
            foreach (RaycastHit2D hit in _surfaceHits)
            {
                if (hit.collider != collider || hit.normal.sqrMagnitude < 0.0001f)
                    continue;
                point = hit.point;
                return hit.normal;
            }
            return outward;
        }

        private void OnDisable()
        {
            CancelAttack();
        }
    }
}
