using GDH;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using KYM.CombatSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(Rigidbody2D))]
    public class PlayerController : ModuleOwner
    {
        [SerializeField] private TextWeaponModule _weapon;
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        private PlayerInputReader _input;
        private PlayerMovementModule _movement;
        private PlayerRenderer _renderer;
        private WordThrowModule _wordThrow;
        private bool _meleePressed;
        private bool _deathHandled;

        public PlayerDashSkill DashSkill { get; private set; }
        public HealthModule Health { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            _input = GetComponent<PlayerInputReader>();
            _movement = GetModule<PlayerMovementModule>();
            _renderer = GetModule<PlayerRenderer>();
            DashSkill = GetModule<PlayerDashSkill>();
            if (_weapon == null)
                _weapon = GetComponentInChildren<TextWeaponModule>();
            _wordThrow = GetComponentInChildren<WordThrowModule>();
            Health = GetModule<HealthModule>();
        }

        private void OnEnable()
        {
            if (_deathHandled || Health != null && Health.IsDead)
            {
                enabled = false;
                return;
            }
            _input.MoveChanged += _movement.SetMoveInput;
            if (Health != null)
            {
                Health.OnDamaged += OnDamaged;
                Health.OnDeath += HandleDeath;
                Health.OnHealthChanged += HandleHealthChanged;
            }
            _input.PointerPositionChanged += _renderer.SetPointerScreenPosition;
            _input.AttackRequested += ReleaseMelee;
            _input.AttackChargeStarted += BeginMelee;
            _input.AttackCanceled += CancelMelee;
            _input.ThrowRequested += ThrowWord;
            _input.ThrowCanceled += CancelThrow;
            _input.DashRequested += UseDash;
            _movement.SetMoveInput(_input.MoveInput);
            if (_input.HasPointerPosition)
                _renderer.SetPointerScreenPosition(_input.PointerScreenPosition);
        }

        private void OnDisable()
        {
            _input.MoveChanged -= _movement.SetMoveInput;
            if (Health != null)
            {
                Health.OnDamaged -= OnDamaged;
                Health.OnDeath -= HandleDeath;
                Health.OnHealthChanged -= HandleHealthChanged;
            }
            StopHitBlink();
            _input.AttackRequested -= ReleaseMelee;
            _input.AttackChargeStarted -= BeginMelee;
            _input.AttackCanceled -= CancelMelee;
            CancelMelee();
            _input.ThrowRequested -= ThrowWord;
            _input.ThrowCanceled -= CancelThrow;
            CancelThrow();
            _input.DashRequested -= UseDash;
            DashSkill?.Cancel();
            _weapon?.CancelAttack();
            _input.PointerPositionChanged -= _renderer.SetPointerScreenPosition;
            _movement.SetMoveInput(Vector2.zero);
            _renderer.ClearTarget();
        }

        public void UseSkill()
        {
            if (!isActiveAndEnabled || Health != null && Health.IsDead)
                return;

            _weapon?.TryAttack();
        }

        private void BeginMelee()
        {
            if (!isActiveAndEnabled || _weapon == null || Health != null && Health.IsDead)
                return;
            _meleePressed = true;
            _weapon.EnsureMeleeCharge();
        }

        private void Update()
        {
            // Recover missed starts and charges interrupted by animation or inventory changes.
            if (_input != null && _input.IsAttackHeld && _weapon != null &&
                (!_weapon.HasMeleeInput || !_weapon.IsChargingMelee))
                BeginMelee();
        }

        private void ReleaseMelee()
        {
            if (!_meleePressed)
                return;
            _meleePressed = false;
            if (!isActiveAndEnabled || _weapon == null || Health != null && Health.IsDead)
            {
                CancelMelee();
                return;
            }
            _weapon.ReleaseMeleeCharge();
        }

        private void CancelMelee()
        {
            _meleePressed = false;
            if (_weapon != null && _weapon.HasMeleeInput)
                _weapon.CancelAttack();
        }

        public void UseDash()
        {
            if (isActiveAndEnabled && (Health == null || !Health.IsDead))
                DashSkill?.TryUse();
        }

        public void ThrowWord()
        {
            if (isActiveAndEnabled && (Health == null || !Health.IsDead) && _renderer != null)
                _wordThrow?.TryThrow(_input.HasPointerPosition
                    ? _renderer.GetAimDirection(_input.PointerScreenPosition)
                    : _renderer.FacingDirection);
        }

        private void CancelThrow()
        {
            _wordThrow?.Cancel();
        }

        private void OnDamaged(float damage, Vector2 knockback)
        {
            _movement?.ApplyKnockback(knockback);
            if (_screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new PlayerDamagedScreenFeedbackRequestedEvent());
            if (Health != null && !Health.IsDead)
                _renderer?.BeginHitBlink(Health.InvulnerabilityRemaining);
        }

        private void HandleDeath()
        {
            if (_deathHandled)
                return;
            _deathHandled = true;

            StopHitBlink();
            // OnDisable cancels attacks/throws/dashes and removes gameplay input subscriptions.
            enabled = false;
            _input.enabled = false;
            _movement.enabled = false;
            if (DashSkill != null)
                DashSkill.enabled = false;
            if (_wordThrow != null)
                _wordThrow.enabled = false;

            // Clear the equipped text while its inventory listener is still active.
            WordWeaponSession.GameOver();
            if (_weapon != null)
                _weapon.enabled = false;

            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.simulated = false;
            }
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;

            _renderer?.PlayDeath();
        }

        private void StopHitBlink()
        {
            _renderer?.StopHitBlink();
        }

        private void HandleHealthChanged(float current, float maximum)
        {
            if (Health != null && !Health.IsInvulnerable)
                StopHitBlink();
        }
    }
}
