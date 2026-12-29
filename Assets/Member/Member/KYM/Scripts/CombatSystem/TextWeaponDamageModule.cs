using System.Collections.Generic;
using GDH;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;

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

        private readonly List<Collider2D> _results = new List<Collider2D>(32);
        private readonly HashSet<IDamagable> _hitTargets = new HashSet<IDamagable>();
        private Transform _ownerRoot;
        private bool _active;
        private int _version;

        public void Initialize(ModuleOwner owner)
        {
            _ownerRoot = owner != null ? owner.transform : transform.root;
        }

        public void CopySettingsFrom(TextWeaponDamageModule source)
        {
            _ownerRoot = source._ownerRoot;
            _damage = source._damage;
            _knockback = source._knockback;
            _damageLayers = source._damageLayers;
            _hitTriggers = source._hitTriggers;
            _screenFeedbackChannel = source._screenFeedbackChannel;
            _effectChannel = source._effectChannel;
            _hitEffect = source._hitEffect;
        }

        public bool IsOwner(Collider2D collider)
        {
            return _ownerRoot != null && collider.transform.IsChildOf(_ownerRoot);
        }

        public void BeginAttack()
        {
            _version++;
            _hitTargets.Clear();
            _active = true;
        }

        public void CancelAttack()
        {
            _version++;
            _active = false;
            _hitTargets.Clear();
        }

        public int Cast(Renderer textRenderer)
        {
            if (!_active || !isActiveAndEnabled || textRenderer == null || !textRenderer.enabled || _damage <= 0f)
                return 0;
            Transform visual = textRenderer.transform;
            Bounds bounds = textRenderer.localBounds;
            Vector2 center = visual.TransformPoint(bounds.center);
            Vector3 scale = visual.lossyScale;
            Vector2 size = new Vector2(Mathf.Abs(bounds.size.x * scale.x), Mathf.Abs(bounds.size.y * scale.y));
            return Cast(center, size, visual.eulerAngles.z);
        }

        public int Cast(Vector2 center, Vector2 size, float angle, float damageMultiplier = 1f)
        {
            if (!_active || !isActiveAndEnabled || _damage <= 0f || Time.timeScale <= 0f)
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

        public bool TryHit(Collider2D collider, float damageMultiplier = 1f, Vector2? hitPoint = null)
        {
            if (!_active || !isActiveAndEnabled || Time.timeScale <= 0f || _damage <= 0f ||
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
            if (effectChannel != null && hitEffect != null)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                var data = new EffectPlayData(effectPosition, Quaternion.Euler(0f, 0f, angle), Color.white);
                effectEvent = new EffectCreateEvent(hitEffect, data);
            }

            target.TakeDamage(_damage * damageMultiplier, direction.normalized * _knockback);
            if (effectEvent != null && effectChannel != null)
                effectChannel.RaiseEvent(effectEvent);
            if (screenFeedbackChannel != null)
                screenFeedbackChannel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
            return true;
        }

        private void OnDisable()
        {
            CancelAttack();
        }
    }
}
