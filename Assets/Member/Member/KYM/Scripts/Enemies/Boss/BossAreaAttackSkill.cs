using System.Collections.Generic;
using GDH;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossAreaAttackSkill : BossSkill
    {
        [SerializeField, Min(0f)] private float _radius = 2f;
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField, Min(0f)] private float _knockback = 3f;
        [SerializeField] private LayerMask _damageLayers = ~0;
        [SerializeField] private bool _hitTriggers = true;

        private readonly List<Collider2D> _results = new List<Collider2D>();
        private readonly HashSet<IDamagable> _hitTargets = new HashSet<IDamagable>();
        protected LayerMask DamageLayers => _damageLayers;

        protected override void OnStarted()
        {
            ResetHitTargets();
        }

        protected void ResetHitTargets() => _hitTargets.Clear();

        protected override void OnExecute()
        {
            ApplyDamage();
        }

        protected void ApplyDamage()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = _hitTriggers;
            _results.Clear();
            Physics2D.OverlapCircle(Owner.Body.position, _radius, filter, _results);
            foreach (Collider2D collider in _results)
            {
                if (!IsRunning || !Owner.isActiveAndEnabled || Owner.Health.IsDead)
                    break;
                TryDamageCollider(collider);
            }
        }

        protected bool TryDamageCollider(Collider2D collider)
        {
            if (!IsRunning || !Owner.isActiveAndEnabled || Owner.Health.IsDead || collider == null ||
                (collider.isTrigger && !_hitTriggers) ||
                collider.transform.IsChildOf(Owner.transform) ||
                (_damageLayers.value & (1 << collider.gameObject.layer)) == 0)
                return false;
            IDamagable target = collider.GetComponentInParent<IDamagable>();
            if (target == null)
            {
                ModuleOwner targetOwner = collider.GetComponentInParent<ModuleOwner>();
                if (targetOwner != null)
                    target = targetOwner.GetComponentInChildren<IDamagable>();
                else if (collider.attachedRigidbody != null)
                    target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
            }
            if (target == null || target is Object obj && obj == null || target.IsDead)
                return false;
            if (target is Component component &&
                (!component.gameObject.activeInHierarchy || component.transform.IsChildOf(Owner.transform)))
                return false;
            if (!_hitTargets.Add(target))
                return false;
            Vector2 direction = (Vector2)collider.bounds.center - Owner.Body.position;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.up;
            target.TakeDamage(_damage, direction.normalized * _knockback);
            return true;
        }
    }
}
