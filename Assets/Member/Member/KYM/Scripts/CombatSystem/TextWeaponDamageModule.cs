using System.Collections.Generic;
using GDH;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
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

        private readonly List<Collider2D> _results = new List<Collider2D>(32);
        private readonly HashSet<IDamagable> _hitTargets = new HashSet<IDamagable>();
        private Transform _ownerRoot;
        private bool _active;
        private int _version;

        public void Initialize(ModuleOwner owner)
        {
            _ownerRoot = owner != null ? owner.transform : transform.root;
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
            int version = _version;
            Transform visual = textRenderer.transform;
            Bounds bounds = textRenderer.localBounds;
            Vector2 center = visual.TransformPoint(bounds.center);
            Vector3 scale = visual.lossyScale;
            Vector2 size = new Vector2(Mathf.Abs(bounds.size.x * scale.x), Mathf.Abs(bounds.size.y * scale.y));
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = _hitTriggers;
            _results.Clear();
            Physics2D.OverlapBox(center, size, visual.eulerAngles.z, filter, _results);
            int hits = 0;
            foreach (Collider2D collider in _results)
            {
                if (!_active || version != _version || !isActiveAndEnabled)
                    break;
                if (collider == null || collider.transform.IsChildOf(_ownerRoot))
                    continue;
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
                    continue;
                if (target is Component component &&
                    (!component.gameObject.activeInHierarchy || component.transform.IsChildOf(_ownerRoot)))
                    continue;
                if (!_hitTargets.Add(target))
                    continue;
                Vector2 direction = (Vector2)collider.bounds.center - (Vector2)transform.position;
                if (direction.sqrMagnitude < 0.0001f)
                    direction = transform.right;
                target.TakeDamage(_damage, direction.normalized * _knockback);
                hits++;
                if (_screenFeedbackChannel != null)
                    _screenFeedbackChannel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
            }
            return hits;
        }

        private void OnDisable()
        {
            CancelAttack();
        }
    }
}
