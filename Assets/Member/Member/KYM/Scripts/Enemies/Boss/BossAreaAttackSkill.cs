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

        protected override void OnStarted()
        {
            _hitTargets.Clear();
        }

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
                if (collider == null || collider.transform.IsChildOf(Owner.transform))
                    continue;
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
                    continue;
                if (target is Component component &&
                    (!component.gameObject.activeInHierarchy || component.transform.IsChildOf(Owner.transform)))
                    continue;
                if (!_hitTargets.Add(target))
                    continue;
                Vector2 direction = (Vector2)collider.bounds.center - Owner.Body.position;
                target.TakeDamage(_damage, direction.normalized * _knockback);
            }
        }
    }
}
