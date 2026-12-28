using System;
using System.Collections.Generic;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Bullet : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _speed = 15f;
        [SerializeField, Min(0.01f)] private float _lifetime = 3f;
        [SerializeField] private LayerMask _hitLayers = Physics2D.DefaultRaycastLayers;

        private readonly List<RaycastHit2D> _castResults = new List<RaycastHit2D>();
        private Rigidbody2D _body;
        private CircleCollider2D _collider;
        private ContactFilter2D _hitFilter;
        private Vector2 _direction;
        private float _remainingLifetime;
        private bool _isFlying;

        public Transform Owner { get; private set; }
        public bool IsFlying => _isFlying;

        /// <summary>Raised once on impact, before this bullet is destroyed.</summary>
        public event Action<Bullet, Collider2D> Hit;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CircleCollider2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _collider.isTrigger = true;
        }

        /// <summary>
        /// Call after spawning at the muzzle. The sprite's forward axis is local +X.
        /// Pass the shooter's root transform to ignore its child colliders.
        /// </summary>
        public bool Launch(Vector2 direction, Transform owner = null)
        {
            if (!isActiveAndEnabled || _isFlying || direction.sqrMagnitude < 0.0001f)
                return false;

            Owner = owner;
            _direction = direction.normalized;
            _remainingLifetime = Mathf.Max(0.01f, _lifetime);
            _hitFilter = new ContactFilter2D();
            _hitFilter.SetLayerMask(_hitLayers);
            _hitFilter.useTriggers = true;
            _body.rotation = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            _isFlying = true;
            return true;
        }

        private void FixedUpdate()
        {
            if (!_isFlying)
                return;

            float stepTime = Mathf.Min(Time.fixedDeltaTime, _remainingLifetime);
            float distance = Mathf.Max(0f, _speed) * stepTime;
            _castResults.Clear();
            _collider.Cast(_direction, _hitFilter, _castResults, distance);

            // Choose the nearest valid hit, even when the cast also finds the shooter.
            int nearestIndex = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < _castResults.Count; i++)
            {
                RaycastHit2D hit = _castResults[i];
                if (CanHit(hit.collider) && hit.distance < nearestDistance)
                {
                    nearestIndex = i;
                    nearestDistance = hit.distance;
                }
            }

            if (nearestIndex >= 0)
            {
                _body.position += _direction * nearestDistance;
                HandleHit(_castResults[nearestIndex].collider);
                return;
            }

            _body.MovePosition(_body.position + _direction * distance);
            _remainingLifetime -= stepTime;
            if (_remainingLifetime <= 0f)
                Despawn();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Also handle overlaps at the spawn position.
            if (_isFlying && CanHit(other))
                HandleHit(other);
        }

        private bool CanHit(Collider2D other)
        {
            if (other == null || other.attachedRigidbody == _body)
                return false;

            if ((_hitLayers.value & (1 << other.gameObject.layer)) == 0)
                return false;

            return Owner == null || !other.transform.IsChildOf(Owner);
        }

        private void HandleHit(Collider2D other)
        {
            _isFlying = false;
            _collider.enabled = false;
            try
            {
                // TODO: Connect the team's IDamageable here once its contract is available.
                // Damage calculation is intentionally deferred; subscribers can observe hits.
                Hit?.Invoke(this, other);
            }
            finally
            {
                Despawn();
            }
        }

        private void Despawn()
        {
            _isFlying = false;
            _collider.enabled = false;
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            _isFlying = false;
            Owner = null;
        }
    }
}
