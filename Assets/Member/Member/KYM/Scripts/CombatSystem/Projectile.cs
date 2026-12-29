using System.Collections.Generic;
using GDH;
using GGMLib.ModuleSystems;
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.CombatSystem
{
    [MovedFrom(true, "Member.Member.KYM.Scripts.Enemies.Boss", "Assembly-CSharp", "BossSpikeProjectile")]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _speed = 8f;
        [SerializeField, Min(0f)] private float _damage = 10f;
        [SerializeField, Min(0f)] private float _knockback = 2f;
        [SerializeField, Min(0.02f)] private float _lifetime = 5f;
        [SerializeField] private LayerMask _damageLayers = ~0;
        [SerializeField] private LayerMask _wallLayers;
        [Tooltip("0은 벽에서 소멸, -1은 수명 동안 무제한 반사입니다.")]
        [SerializeField, Min(-1)] private int _wallBounces;
        [Header("소멸 이펙트")]
        [SerializeField] private GameEventChannelSO _effectChannel;
        [SerializeField] private PoolItemSO _despawnEffect;

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private Rigidbody2D _body;
        private Transform _owner;
        private float _remaining;
        private bool _launched;
        private bool _despawning;
        private int _bouncesRemaining;
        private float _currentSpeed;
        private float _flightAcceleration;
        private float _maximumFlightSpeed;
        private float _currentDamage;
        private BossActor _pursuitOwner;
        private List<Collider2D> _overlaps;
        private Transform _contactTarget;
        private GameEventChannelSO _reflectedEffectChannel;
        private PoolItemSO _reflectedHitEffect;
        private PoolItemSO _reflectedBossHitParticles;
        private GameEventChannelSO _reflectedScreenFeedbackChannel;

        public Vector2 Direction { get; private set; }
        public bool IsFlying => _launched;
        public LayerMask WallLayers => _wallLayers;
        public Transform Owner => _owner;
        public void SetWallBounces(int count) => _wallBounces = Mathf.Max(-1, count);

        /// <summary>Configure this flight after Launch. Unconfigured projectiles retain constant speed.</summary>
        public void ConfigureFlight(float initialSpeed, float acceleration, float maximumSpeed, float minimumLifetime)
        {
            _currentSpeed = Mathf.Max(0f, initialSpeed);
            _flightAcceleration = Mathf.Max(0f, acceleration);
            _maximumFlightSpeed = Mathf.Max(_currentSpeed, maximumSpeed);
            _remaining = Mathf.Max(_remaining, minimumLifetime);
            if (_launched && _body != null)
                _body.linearVelocity = Direction * _currentSpeed;
        }

        public bool TryReflect(Transform newOwner, Vector2 direction, LayerMask damageLayers)
        {
            if (!_launched || _overlaps != null || _despawning || !isActiveAndEnabled || newOwner == null ||
                _owner == newOwner || direction.sqrMagnitude < 0.0001f || Time.timeScale <= 0f)
                return false;
            _owner = newOwner;
            _damageLayers = damageLayers;
            Direction = direction.normalized;
            _currentSpeed *= 1.5f;
            _currentDamage = 5f;
            _body.rotation = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            _body.linearVelocity = Direction * _currentSpeed;
            return true;
        }

        public void SetReflectedHitEffects(GameEventChannelSO channel, PoolItemSO hitEffect,
            PoolItemSO bossHitParticles, GameEventChannelSO screenFeedbackChannel)
        {
            _reflectedEffectChannel = channel;
            _reflectedHitEffect = hitEffect;
            _reflectedBossHitParticles = bossHitParticles;
            _reflectedScreenFeedbackChannel = screenFeedbackChannel;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            bool hasCollider = false;
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
            {
                if (collider.attachedRigidbody != _body)
                    continue;
                collider.isTrigger = true;
                hasCollider = true;
            }
            if (!hasCollider)
            {
                Debug.LogError($"{name}: Projectile requires a Collider2D attached to its Rigidbody2D.", this);
                enabled = false;
            }
        }

        /// <summary>Owner is the firing entity root, so its child colliders are ignored.</summary>
        public void Launch(Transform owner, Vector2 direction)
        {
            if (_body == null)
                Awake();
            if (!isActiveAndEnabled)
                return;
            _owner = owner;
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _body.rotation = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            _remaining = _lifetime;
            _bouncesRemaining = _wallBounces;
            _despawning = false;
            _launched = true;
            _currentSpeed = _speed;
            _flightAcceleration = 0f;
            _maximumFlightSpeed = _speed;
            _currentDamage = _damage;
            _reflectedEffectChannel = null;
            _reflectedHitEffect = null;
            _reflectedBossHitParticles = null;
            _reflectedScreenFeedbackChannel = null;
            _body.linearVelocity = Direction * _currentSpeed;
        }

        private void FixedUpdate()
        {
            Tick(Time.fixedDeltaTime);
        }

        public void BeginPursuit(BossActor boss, float speed)
        {
            _pursuitOwner = boss;
            _currentSpeed = speed;
            _overlaps = new List<Collider2D>();
            _body.linearVelocity = Vector2.zero;
        }

        private void TickPursuit(float deltaTime)
        {
            if (_pursuitOwner == null || !_pursuitOwner.isActiveAndEnabled || _pursuitOwner.IsDead ||
                _pursuitOwner.Phases.CurrentPhase != 2)
            {
                Despawn();
                return;
            }
            if (!_pursuitOwner.HasTarget)
            {
                _body.linearVelocity = Vector2.zero;
                _contactTarget = null;
                return;
            }

            Transform target = _pursuitOwner.Target;
            Vector2 offset = (Vector2)target.position - _body.position;
            if (offset.sqrMagnitude > 0.0001f)
            {
                Direction = offset.normalized;
                _body.rotation = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            }
            _body.linearVelocity = Vector2.ClampMagnitude(offset / deltaTime, _currentSpeed);

            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = true;
            _body.Overlap(filter, _overlaps);
            foreach (Collider2D collider in _overlaps)
            {
                if (!collider.transform.IsChildOf(target))
                    continue;
                if (_contactTarget == target)
                    return;
                IDamagable health = FindTarget(collider);
                if (health == null)
                    continue;
                _contactTarget = target;
                PlayerDamageFeedback.Apply(health, _owner, _currentDamage, Direction * _knockback,
                    collider.ClosestPoint(_body.position), -Direction);
                return;
            }
            _contactTarget = null;
        }

        internal void Tick(float deltaTime)
        {
            if (!_launched)
                return;
            if (_overlaps != null)
            {
                TickPursuit(deltaTime);
                return;
            }
            _remaining -= Mathf.Max(0f, deltaTime);
            if (_remaining <= 0f)
            {
                Despawn();
                return;
            }

            if (_flightAcceleration > 0f && _currentSpeed < _maximumFlightSpeed)
            {
                _currentSpeed = Mathf.Min(_maximumFlightSpeed,
                    _currentSpeed + _flightAcceleration * Mathf.Max(0f, deltaTime));
                _body.linearVelocity = Direction * _currentSpeed;
            }

            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers.value | _wallLayers.value);
            filter.useTriggers = true;
            _hits.Clear();
            _body.Cast(Direction, filter, _hits, _currentSpeed * Mathf.Max(0f, deltaTime));
            Collider2D closest = null;
            float distance = float.PositiveInfinity;
            Vector2 impactPoint = _body.position;
            Vector2 impactNormal = -Direction;
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.distance < distance && IsHitCandidate(hit.collider) &&
                    (!IsBouncingWall(hit.collider) || Vector2.Dot(Direction, hit.normal) < -0.0001f))
                {
                    closest = hit.collider;
                    distance = hit.distance;
                    impactPoint = hit.point;
                    impactNormal = hit.normal;
                }
            }
            if (closest != null && IsBouncingWall(closest))
            {
                // Process all approaching faces at a corner before moving away.
                Vector2 incoming = Direction;
                Vector2 separation = Vector2.zero;
                foreach (RaycastHit2D hit in _hits)
                {
                    if (!IsHitCandidate(hit.collider) || !IsBouncingWall(hit.collider) ||
                        hit.distance > distance + 0.005f || Vector2.Dot(Direction, hit.normal) >= -0.0001f)
                        continue;
                    Direction = Vector2.Reflect(Direction, hit.normal).normalized;
                    separation += hit.normal * 0.005f;
                }
                _body.position += incoming * Mathf.Max(0f, distance - 0.005f) + separation;
                _body.rotation = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
                _body.linearVelocity = Direction * _currentSpeed;
                if (_bouncesRemaining > 0)
                    _bouncesRemaining--;
            }
            else if (closest != null)
                Hit(closest, impactPoint, impactNormal);
        }

        private bool IsBouncingWall(Collider2D collider) => collider != null &&
            _bouncesRemaining != 0 && (_wallLayers.value & (1 << collider.gameObject.layer)) != 0;

        private bool IsHitCandidate(Collider2D collider)
        {
            if (collider == null || !collider.gameObject.activeInHierarchy ||
                collider.transform.IsChildOf(transform) ||
                (_owner != null && collider.transform.IsChildOf(_owner)) ||
                collider.GetComponentInParent<Projectile>() != null)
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
            if (!_launched || _overlaps != null || IsBouncingWall(other) || !IsHitCandidate(other))
                return;

            Vector2 point = other.ClosestPoint(_body.position);
            Vector2 normal = _body.position - point;
            Hit(other, point, normal.sqrMagnitude > .0001f ? normal.normalized : -Direction);
        }

        private void Hit(Collider2D collider, Vector2 hitPoint, Vector2 hitNormal)
        {
            if (!_launched || _despawning)
                return;
            Vector3 effectPosition = new Vector3(hitPoint.x, hitPoint.y, transform.position.z);
            GameEventChannelSO effectChannel = _effectChannel;
            PoolItemSO despawnEffect = _despawnEffect;
            IDamagable target = (_wallLayers.value & (1 << collider.gameObject.layer)) == 0
                ? FindTarget(collider)
                : null;
            float damage = _currentDamage;
            Vector2 knockback = Direction * _knockback;
            GameEventChannelSO hitEffectChannel = _reflectedEffectChannel;
            GameEventChannelSO screenFeedbackChannel = _reflectedScreenFeedbackChannel;
            bool hitTarget = target != null;
            EffectCreateEvent hitEffectEvent = null;
            EffectCreateEvent particleEvent = null;
            if (target != null && hitEffectChannel != null)
            {
                if (_reflectedHitEffect != null)
                {
                    float angle = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
                    var data = new EffectPlayData(effectPosition, Quaternion.Euler(0f, 0f, angle), Color.white);
                    hitEffectEvent = new EffectCreateEvent(_reflectedHitEffect, data);
                }
                BossActor boss = collider.GetComponentInParent<BossActor>();
                if (boss != null && _reflectedBossHitParticles != null)
                {
                    float angle = Mathf.Atan2(hitNormal.y, hitNormal.x) * Mathf.Rad2Deg;
                    var data = new EffectPlayData(effectPosition, Quaternion.Euler(0f, 0f, angle), boss.HitParticleColor);
                    particleEvent = new EffectCreateEvent(_reflectedBossHitParticles, data);
                }
            }
            // Mark consumed before damage callbacks, which may cause more trigger callbacks.
            _launched = false;
            _body.linearVelocity = Vector2.zero;
            PlayerDamageFeedback.Apply(target, _owner, damage, knockback, effectPosition, hitNormal);
            if (hitEffectEvent != null && hitEffectChannel != null)
                hitEffectChannel.RaiseEvent(hitEffectEvent);
            if (particleEvent != null && hitEffectChannel != null)
                hitEffectChannel.RaiseEvent(particleEvent);
            if (hitTarget && screenFeedbackChannel != null)
                screenFeedbackChannel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
            DespawnAt(effectPosition, effectChannel, despawnEffect);
        }

        private void Despawn()
        {
            DespawnAt(transform.position, _effectChannel, _despawnEffect);
        }

        private void DespawnAt(Vector3 position, GameEventChannelSO effectChannel, PoolItemSO effect)
        {
            if (_despawning)
                return;
            _despawning = true;
            _launched = false;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
            if (effectChannel != null && effect != null)
            {
                float angle = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
                var data = new EffectPlayData(position, Quaternion.Euler(0f, 0f, angle), Color.white);
                effectChannel.RaiseEvent(new EffectCreateEvent(effect, data));
            }
            if (this == null)
                return;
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
