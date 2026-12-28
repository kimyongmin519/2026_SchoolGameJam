using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class MeleeWeapon : Weapon
    {
        [Tooltip("Fallback combo when the equipped WeaponDataSO has no combo array. Prefer per-weapon data.")]
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();
        [Tooltip("Time after an attack finishes before the next click returns to the first attack.")]
        [SerializeField, Min(0f)] private float _comboResetDelay = 0.6f;
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;

        private readonly MeleeComboSequence _combo = new MeleeComboSequence();
        private int _finishedFrame = -1;

        public override bool SupportsPrimaryAttack => true;
        private IReadOnlyList<AnimParamSO> ActiveComboAttacks => CurrentWeapon != null && CurrentWeapon.ComboAttacks.Count > 0
            ? CurrentWeapon.ComboAttacks
            : _comboAttacks ?? Array.Empty<AnimParamSO>();
        public int ComboCount => ActiveComboAttacks.Count;
        public bool IsAttacking => _combo.IsAttacking;
        public int CurrentComboStep => _combo.CurrentStep + 1;
        // Uses one-based attack numbers, matching CurrentComboStep. Zero means idle.
        public event Action<int> ComboAttackStarted;

        protected override void Awake()
        {
            base.Awake();
            if (_renderer == null)
                _renderer = GetComponentInParent<PlayerRenderer>();
            _combo.Configure(ComboCount);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished += HandleAnimationFinished;
        }

        protected override void OnDisable()
        {
            ResetCombo();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished -= HandleAnimationFinished;
            base.OnDisable();
        }

        public override bool TryAttack()
        {
            if (!CanAttack() || (_renderer.IsPlayingAnimation && !_combo.IsAttacking))
                return false;
            _combo.Configure(ComboCount);
            if (!_combo.TryRequest(Time.time, out int step))
                return false;
            return step < 0 || StartAttack(step);
        }

        protected override void Update()
        {
            base.Update();
            if (!CanAttack())
            {
                ResetCombo();
                return;
            }
            // Starting on a later frame avoids consuming the previous clip's end event twice.
            if (Time.frameCount > _finishedFrame && !_renderer.IsPlayingAnimation &&
                _combo.TryConsumeBuffered(out int step))
                StartAttack(step);
        }

        protected override void OnWeaponChangeStarted()
        {
            ResetCombo();
            base.OnWeaponChangeStarted();
        }

        public void ResetCombo()
        {
            bool wasAttacking = _combo.IsAttacking;
            _combo.Reset();
            if (wasAttacking && _renderer != null)
                _renderer.CancelAnimationPlayback();
        }

        private bool CanAttack()
        {
            return isActiveAndEnabled && !IsChanging && CurrentWeapon != null &&
                CurrentWeapon.SkillType != WeaponSkillType.PunchBarrage &&
                _renderer != null && _renderer.isActiveAndEnabled && ComboCount > 0;
        }

        private bool StartAttack(int step)
        {
            if (step < 0 || step >= ComboCount ||
                !_renderer.TryPlayAnimation(ActiveComboAttacks[step], _animationLayer))
            {
                _combo.Reset();
                return false;
            }

            ComboAttackStarted?.Invoke(step + 1);
            return true;
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (!_combo.IsAttacking)
                return;
            _combo.Complete(completed && CanAttack(), Time.time, _comboResetDelay);
            _finishedFrame = Time.frameCount;
        }
    }
}
