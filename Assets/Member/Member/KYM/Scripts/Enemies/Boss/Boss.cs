using System;
using GDH;
using GGMLib.EventSystem;
using KYM.Enemies.Bosses;
using Member.Member.KYM.Scripts.Agents;
using KYM.Players;
using UnityEngine;

namespace Member.Member.KYM.Scripts.Enemies.Boss
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Boss : Agent, IDamagable
    {
        [SerializeField] private Transform _target;
        [SerializeField] private bool _findPlayerAutomatically = true;
        [SerializeField, Min(0.1f)] private float _targetSearchInterval = 0.5f;
        [SerializeField] private GameEventChannelSO _eventChannel;
        [Header("Contact Damage")]
        [SerializeField, Min(0f)] private float _contactDamage = 1f;
        [SerializeField, Min(0f)] private float _contactKnockback = 7f;
        [SerializeField, Min(0f)] private float _contactDamageCooldown = 0.5f;

        private BossStateMachine _stateMachine;
        private IDamagable _targetHealth;
        private float _nextTargetSearchTime;
        private float _nextContactDamageTime;

        public event Action<BossStateType> StateChanged;
        public Rigidbody2D Body { get; private set; }
        public HealthModule Health => _healthModule;
        public bool IsDead => Health == null || Health.IsDead;
        public BossMovementModule Movement { get; private set; }
        public BossSkillModule Skills { get; private set; }
        public BossPhaseModule Phases { get; private set; }
        public float StunRemaining { get; private set; }
        public Transform Target => _target;
        public BossStateType CurrentState => _stateMachine?.CurrentState ?? BossStateType.Idle;
        public bool HasTarget => _target != null && _target.gameObject.activeInHierarchy &&
            (!(_targetHealth is UnityEngine.Object healthObject) || healthObject != null) &&
            (_targetHealth == null || !_targetHealth.IsDead);
        public float TargetDistance => HasTarget
            ? Vector2.Distance(Body.position, _target.position) : float.PositiveInfinity;

        protected override void Awake()
        {
            base.Awake();
            Body = GetComponent<Rigidbody2D>();
            Body.gravityScale = 0f;
            Body.freezeRotation = true;
            Movement = GetModule<BossMovementModule>();
            Skills = GetModule<BossSkillModule>();
            Phases = GetModule<BossPhaseModule>();
            _stateMachine = new BossStateMachine(this);
            SetTarget(_target);

            if (Health == null || Movement == null || Skills == null)
            {
                Debug.LogError($"{name}: Boss requires HealthModule, one BossMovementModule and BossSkillModule in its children.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_stateMachine == null || Health == null || Movement == null || Skills == null)
                return;
            Health.OnDeath += OnDeath;
            StunRemaining = 0f;
            _nextTargetSearchTime = 0f;
            _stateMachine.Start(Health.IsDead ? BossStateType.Death : BossStateType.Idle);
        }

        private void OnDisable()
        {
            if (Health != null)
                Health.OnDeath -= OnDeath;
            _stateMachine?.Stop();
            Phases?.CancelTransition();
            Skills?.CancelCurrent();
            Movement?.Stop();
        }

        private void FixedUpdate()
        {
            if (Health.IsDead)
            {
                OnDeath();
                return;
            }
            if (!HasTarget && _findPlayerAutomatically && Time.time >= _nextTargetSearchTime)
            {
                _nextTargetSearchTime = Time.time + _targetSearchInterval;
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                SetTarget(player != null ? player.transform : null);
            }
            Phases?.Tick(Time.fixedDeltaTime);
            if (!isActiveAndEnabled || Health.IsDead)
                return;
            if (Phases == null || !Phases.IsTransitioning)
                Skills.TickCooldowns(Time.fixedDeltaTime);
            _stateMachine.Tick(Time.fixedDeltaTime);
        }

        public void SetTarget(Transform target)
        {
            _target = target;
            _targetHealth = target != null ? target.GetComponentInChildren<IDamagable>() : null;
        }

        /// <summary>Call after resetting Health when reusing a defeated boss.</summary>
        public void RestartBattle()
        {
            if (!isActiveAndEnabled || Health == null || Health.IsDead)
                return;
            Skills.CancelCurrent();
            Phases?.ResetPhase();
            Skills.ResetCooldowns();
            StunRemaining = 0f;
            _stateMachine.Start(BossStateType.Idle);
        }

        private void OnDeath()
        {
            StunRemaining = 0f;
            Phases?.CancelTransition();
            _stateMachine.Change(BossStateType.Death);
        }

        public void Stun(float duration)
        {
            if (!isActiveAndEnabled || Health == null || Health.IsDead || duration <= 0f || (Phases != null && Phases.IsTransitioning))
                return;
            StunRemaining = Mathf.Max(StunRemaining, duration);
            _stateMachine.Change(BossStateType.Stun);
        }

        public void TakeDamage(float damage, Vector2 knockback = default)
        {
            // Bosses keep their movement state when hit; only health consumes the damage.
            Health?.TakeDamage(damage, Vector2.zero);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Time.time < _nextContactDamageTime || _contactDamage <= 0f || collision == null)
                return;
            PlayerController player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null || player.Health == null || player.Health.IsDead)
                return;

            Vector2 direction = (Vector2)player.transform.position - Body.position;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.up;
            player.Health.TakeDamage(_contactDamage, direction.normalized * _contactKnockback);
            _nextContactDamageTime = Time.time + _contactDamageCooldown;
        }

        internal void TickStun(float deltaTime)
        {
            StunRemaining = Mathf.Max(0f, StunRemaining - Mathf.Max(0f, deltaTime));
        }

        internal void BeginPhaseTransition()
        {
            StunRemaining = 0f;
            _stateMachine.Change(BossStateType.PhaseTransition);
        }

        internal void NotifyStateChanged(BossStateType state)
        {
            StateChanged?.Invoke(state);
            if (_eventChannel != null && isActiveAndEnabled && CurrentState == state)
                _eventChannel.RaiseEvent(new BossStateChangedEvent(this, state));
        }
    }
}
