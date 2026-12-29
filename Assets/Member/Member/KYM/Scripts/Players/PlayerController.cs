using GDH;
using GGMLib.ModuleSystems;
using KYM.CombatSystem;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(Rigidbody2D))]
    public class PlayerController : ModuleOwner
    {
        [SerializeField] private TextWeaponModule _weapon;
        private PlayerInputReader _input;
        private PlayerMovementModule _movement;
        private PlayerRenderer _renderer;
        private WordThrowModule _wordThrow;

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
            _input.MoveChanged += _movement.SetMoveInput;
            if (Health != null)
                Health.OnDamaged += OnDamaged;
            _input.PointerPositionChanged += _renderer.SetPointerScreenPosition;
            _input.AttackRequested += UseSkill;
            _input.ThrowRequested += ThrowWord;
            _input.ThrowChargeStarted += BeginThrowCharge;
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
                Health.OnDamaged -= OnDamaged;
            _input.AttackRequested -= UseSkill;
            _input.ThrowRequested -= ThrowWord;
            _input.ThrowChargeStarted -= BeginThrowCharge;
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
            if (!isActiveAndEnabled)
                return;

            _weapon?.TryAttack();
        }

        public void UseDash()
        {
            if (isActiveAndEnabled)
                DashSkill?.TryUse();
        }

        public void ThrowWord()
        {
            if (isActiveAndEnabled && _renderer != null)
                _wordThrow?.TryRelease(_input.HasPointerPosition
                    ? _renderer.GetAimDirection(_input.PointerScreenPosition)
                    : _renderer.FacingDirection);
        }

        public void BeginThrowCharge()
        {
            if (isActiveAndEnabled)
                _wordThrow?.TryBeginCharge();
        }

        private void CancelThrow()
        {
            _wordThrow?.Cancel();
        }

        private void OnDamaged(float damage, Vector2 knockback)
        {
            _movement?.ApplyKnockback(knockback);
        }
    }
}
