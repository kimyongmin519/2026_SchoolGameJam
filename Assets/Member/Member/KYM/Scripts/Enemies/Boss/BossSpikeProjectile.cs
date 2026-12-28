using System.Collections.Generic;
using GDH;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class BossSpikeProjectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _speed = 8f;
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField, Min(0f)] private float _knockback = 2f;
        [SerializeField, Min(0.02f)] private float _lifetime = 5f;
        [SerializeField] private LayerMask _damageLayers = ~0;
        [SerializeField] private LayerMask _wallLayers;

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private Rigidbody2D _body;
        private Transform _owner;
        private float _remaining;
        private bool _launched;

        public Vector2 Direction { get; private set; }
        public bool IsFlying => _launched;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        public void Launch(Boss owner, Vector2 direction)
        {
            if (_body == null)
                Awake();
            _owner = owner != null ? owner.transform : null;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _body.rotation = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            _remaining = _lifetime;
            _launched = true;
            _body.linearVelocity = Direction * _speed;
        }

        private void FixedUpdate()
        {
            Tick(Time.fixedDeltaTime);
        }

        internal void Tick(float deltaTime)
        {
            if (!_launched)
                return;
            _remaining -= Mathf.Max(0f, deltaTime);
            if (_remaining <= 0f)
            {
                Despawn();
                return;
            }

            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers.value | _wallLayers.value);
            filter.useTriggers = true;
            _hits.Clear();
            _body.Cast(Direction, filter, _hits, _speed * Mathf.Max(0f, deltaTime));
            Collider2D closest = null;
            float distance = float.PositiveInfinity;
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.distance < distance && IsHitCandidate(hit.collider))
                {
                    closest = hit.collider;
                    distance = hit.distance;
                }
            }
            if (closest != null)
                Hit(closest);
        }

        private bool IsHitCandidate(Collider2D collider)
        {
            if (collider == null || !collider.gameObject.activeInHierarchy ||
                collider.transform.IsChildOf(transform) ||
                (_owner != null && collider.transform.IsChildOf(_owner)) ||
                collider.GetComponentInParent<BossSpikeProjectile>() != null)
                return false;
            int layer = 1 << collider.gameObject.layer;
            return (_wallLayers.value & layer) != 0 ||
                ((_damageLayers.value & layer) != 0 && FindTarget(collider) != null);
        }

        private static IDamagable FindTarget(Collider2D collider)
        {
            IDamagable target = collider.GetComponentInParent<IDamagable>();
            if (target == null)
            {
                ModuleOwner owner = collider.GetComponentInParent<ModuleOwner>();
                if (owner != null)
                    target = owner.GetComponentInChildren<IDamagable>();
                else if (collider.attachedRigidbody != null)
                    target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
            }
            return target == null || target is Object obj && obj == null || target.IsDead ? null : target;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_launched && IsHitCandidate(other))
                Hit(other);
        }

        private void Hit(Collider2D collider)
        {
            // Mark consumed before damage callbacks, which may cause more trigger callbacks.
            _launched = false;
            _body.linearVelocity = Vector2.zero;
            if ((_wallLayers.value & (1 << collider.gameObject.layer)) == 0)
                FindTarget(collider)?.TakeDamage(_damage, Direction * _knockback);
            Despawn();
        }

        private void Despawn()
        {
            _launched = false;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
            gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void OnDisable()
        {
            _launched = false;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
        }
    }
}
