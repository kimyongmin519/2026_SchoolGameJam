using GGMLib.CoreLibrary;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.ObjectPool.Runtime;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 플레이어를 쫓아가 공격하는 기본 적.
    /// 행동은 각 EnemyState가 결정하고, 이 클래스는 상태들이 쓰는 기능을 제공한다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Enemy : ModuleOwner, IPoolable
    {
        private const string PlayerTag = "Player";
        private const float TargetSearchInterval = 0.5f;

        [SerializeField] private EnemyDataSO data;

        [Header("Pool")]
        [SerializeField] private PoolManagerSO poolManager;
        [field: SerializeField] public PoolItemSO PoolItem { get; set; }

        [Header("Event / Feedback - 비워 두면 사용하지 않는다")]
        [Tooltip("죽을 때 EnemyDeadEvent를 보낼 채널")]
        [SerializeField] private GameEventChannelSO enemyChannel;
        [SerializeField] private FeedbackPlayer hitFeedback;
        [SerializeField] private FeedbackPlayer deathFeedback;

        private readonly EnemyStateMachine stateMachine = new();
        private Rigidbody2D body;
        private Collider2D bodyCollider;

        private Transform target;
        private Collider2D targetCollider;
        private IDamagable targetDamagable;
        private float nextTargetSearchTime;
        private float nextAttackTime;
        private bool isFromPool;

        public GameObject GameObject => this != null ? gameObject : null;
        public EnemyDataSO Data => data;
        public HealthModule Health { get; private set; }
        public SpriteAnimator SpriteAnimator { get; private set; }
        public Vector2 LastKnockback { get; private set; }
        public EnemyStateType CurrentState => stateMachine.Current?.Type ?? EnemyStateType.Idle;

        private bool HasTarget =>
            target != null && target.gameObject.activeInHierarchy
            && (targetDamagable == null || !targetDamagable.IsDead);

        #region Unity

        // 컴포넌트를 처음 붙일 때 콜라이더가 없으면 추가한다.
        private void Reset()
        {
            if (!TryGetComponent<Collider2D>(out _)) gameObject.AddComponent<CircleCollider2D>();
        }

        protected override void Awake()
        {
            base.Awake();

            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            Health = GetModule<HealthModule>();
            SpriteAnimator = GetModule<SpriteAnimator>();

            body.gravityScale = 0f;
            body.freezeRotation = true;

            stateMachine.Add(new EnemyIdleState(this));
            stateMachine.Add(new EnemyMoveState(this));
            stateMachine.Add(new EnemyAttackState(this));
            stateMachine.Add(new EnemyHitState(this));
            stateMachine.Add(new EnemyDeathState(this));
        }

        // 풀에서 다시 켜질 때도 처음 상태로 돌아가도록 OnEnable에서 초기화한다.
        private void OnEnable()
        {
            if (data == null)
            {
                Debug.LogError($"{name}: EnemyDataSO가 비어 있습니다.", this);
                enabled = false;
                return;
            }

            Health.Damaged += OnDamaged;
            Health.Died += OnDied;

            Health.ResetHealth(data.MaxHealth);
            SetPhysicsActive(true);
            LastKnockback = Vector2.zero;
            nextAttackTime = 0f;
            nextTargetSearchTime = 0f;
            ChangeState(EnemyStateType.Idle);
        }

        private void OnDisable()
        {
            Health.Damaged -= OnDamaged;
            Health.Died -= OnDied;
        }

        private void FixedUpdate()
        {
            if (target == null) SearchTarget();
            stateMachine.Tick(Time.fixedDeltaTime);
        }

        #endregion

        #region Pool

        // Pool.Pop에서만 불린다. 상태 초기화는 씬에 직접 놓은 적도 함께 쓰는 OnEnable이 맡는다.
        public void ResetItem()
        {
            isFromPool = true;
        }

        /// <summary>풀에서 꺼낸 적은 풀에 돌려놓고, 씬에 직접 놓은 적은 파괴한다.</summary>
        public void Release()
        {
            if (!isFromPool || poolManager == null || PoolItem == null)
            {
                Destroy(gameObject);
                return;
            }

            if (hitFeedback != null) hitFeedback.StopAllFeedbacks();
            if (deathFeedback != null) deathFeedback.StopAllFeedbacks();
            poolManager.Push(this);
        }

        #endregion

        #region State

        public void ChangeState(EnemyStateType type)
        {
            stateMachine.Change(type);
        }
        /// <summary>대상과의 거리, 공격 쿨타임에 따라 다음 행동을 고른다.</summary>
        public EnemyStateType DecideNextState()
        {
            if (!HasTarget) return EnemyStateType.Idle;
            if (!IsTargetInRange()) return EnemyStateType.Move;
            return Time.time >= nextAttackTime ? EnemyStateType.Attack : EnemyStateType.Idle;
        }
        private void OnDamaged(float damage, Vector2 knockback)
        {
            if (Health.IsDead) return;

            if (hitFeedback != null) hitFeedback.PlayAllFeedbacks();
            if (data.HitDuration <= 0f) return;

            LastKnockback = knockback;
            ChangeState(EnemyStateType.Hit);
        }
        private void OnDied()
        {
            ChangeState(EnemyStateType.Death);

            if (deathFeedback != null) deathFeedback.PlayAllFeedbacks();
            if (enemyChannel != null) enemyChannel.RaiseEvent(new EnemyDeadEvent(this));
        }

        #endregion

        #region Target

        /// <summary>쫓아갈 대상을 직접 지정한다. 지정하지 않으면 Player 태그로 찾는다.</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            targetCollider = target != null ? target.GetComponentInChildren<Collider2D>() : null;
            targetDamagable = target != null ? target.GetComponentInChildren<IDamagable>() : null;

            if (target != null && targetDamagable == null)
                Debug.LogWarning($"{target.name}에 IDamagable(Health)이 없어 적이 피해를 줄 수 없습니다.", target);
        }

        private void SearchTarget()
        {
            if (Time.time < nextTargetSearchTime) return;
            nextTargetSearchTime = Time.time + TargetSearchInterval;

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            if (player != null) SetTarget(player.transform);
        }

        private bool IsTargetInRange()
        {
            // 덩치가 달라도 사거리가 같게 느껴지도록 콜라이더 표면 사이의 거리로 잰다.
            if (bodyCollider != null && targetCollider != null)
            {
                ColliderDistance2D gap = bodyCollider.Distance(targetCollider);
                if (gap.isValid) return gap.distance <= data.AttackRange;
            }

            return Vector2.Distance(body.position, target.position) <= data.AttackRange;
        }

        #endregion

        #region Action

        public void MoveToTarget()
        {
            Vector2 direction = ((Vector2)target.position - body.position).normalized;
            SetVelocity(direction * data.MoveSpeed);
            LookAtTarget();
        }

        public void Stop()
        {
            SetVelocity(Vector2.zero);
        }

        public void SetVelocity(Vector2 velocity)
        {
            body.linearVelocity = velocity;
        }

        public void LookAtTarget()
        {
            if (target == null) return;

            float directionX = target.position.x - body.position.x;
            if (Mathf.Abs(directionX) < 0.01f) return;

            SpriteAnimator.SetFlipX(directionX > 0f != data.IsSpriteFacingRight);
        }

        /// <summary>공격 시점에 아직 사거리 안에 있는 대상에게 피해를 준다. 원거리 적은 재정의해서 쓴다.</summary>
        public virtual void Attack()
        {
            nextAttackTime = Time.time + data.AttackCooldown;

            if (HasTarget && targetDamagable != null && IsTargetInRange())
                targetDamagable.TakeDamage(data.AttackDamage);
        }

        public void SetPhysicsActive(bool isActive)
        {
            body.simulated = isActive;
        }

        #endregion
    }
}
