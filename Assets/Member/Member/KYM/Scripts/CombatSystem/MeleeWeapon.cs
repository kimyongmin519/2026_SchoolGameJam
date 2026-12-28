using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using KYM.Players;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class MeleeWeapon : Weapon
    {
        [Tooltip("Fallback combo when the equipped WeaponDataSO has no combo array. Prefer per-weapon data.")]
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();
        [Tooltip("A fresh input within this time after attack completion continues the combo. Active attacks ignore input.")]
        [SerializeField, Min(0f)] private float _comboResetDelay = 0.6f;
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;

        private readonly MeleeComboSequence _combo = new MeleeComboSequence();
        private AgentTrigger _attackEvents;
        private bool _damageCastPerformed;
        private bool _hitEventKnown;
        private bool _usesHitEvent;

        public override bool SupportsPrimaryAttack => AttackWeapon != null &&
            AttackWeapon.AttackType == WeaponAttackType.Projectile ? base.SupportsPrimaryAttack : true;
        private IReadOnlyList<AnimParamSO> ActiveComboAttacks => AttackWeapon != null && AttackWeapon.ComboAttacks.Count > 0
            ? AttackWeapon.ComboAttacks
            : _comboAttacks ?? Array.Empty<AnimParamSO>();
        public int ComboCount => ActiveComboAttacks.Count;
        public override bool IsAttacking => _combo.IsAttacking || base.IsAttacking;
        public int CurrentComboStep => _combo.CurrentStep + 1;
        // Uses one-based attack numbers, matching CurrentComboStep. Zero means idle.
        public event Action<int> ComboAttackStarted;

        protected override void Awake()
        {
            base.Awake();
            if (_renderer == null)
                _renderer = GetComponentInParent<PlayerRenderer>();
            if (_renderer != null)
                _attackEvents = _renderer.GetComponent<AgentTrigger>();
            _combo.Configure(ComboCount);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished += HandleAnimationFinished;
            if (_attackEvents != null)
                _attackEvents.OnAttackEvent += CastAttackDamage;
        }

        protected override void OnDisable()
        {
            ResetCombo();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished -= HandleAnimationFinished;
            if (_attackEvents != null)
                _attackEvents.OnAttackEvent -= CastAttackDamage;
            base.OnDisable();
        }

        public override bool TryAttack()
        {
            if (AttackWeapon != null && AttackWeapon.AttackType == WeaponAttackType.Projectile)
                return base.TryAttack();
            if (!CanAttack() || (_renderer.IsPlayingAnimation && !_combo.IsAttacking))
                return false;
            _combo.Configure(ComboCount);
            if (!_combo.TryRequest(Time.time, out int step))
                return false;
            return StartAttack(step);
        }

        protected override void Update()
        {
            base.Update();
            if (!CanAttack())
            {
                ResetCombo();
                return;
            }
            if (_combo.IsAttacking &&
                _renderer.TryGetAnimationProgress(out float progress, out bool hasHitEvent))
            {
                _hitEventKnown = true;
                _usesHitEvent = hasHitEvent && _attackEvents != null;
                if (!_usesHitEvent && progress >= AttackWeapon.AttackHitNormalizedTime)
                    CastAttackDamage();
                // A melee input plays one cycle, including clips authored with Loop Time enabled.
                if (progress >= 1f && _combo.IsAttacking)
                    _renderer.CompleteAnimationPlayback();
            }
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
            DamageCaster?.CancelAttack();
            _damageCastPerformed = false;
            if (wasAttacking && _renderer != null)
                _renderer.CancelAnimationPlayback();
        }

        private bool CanAttack()
        {
            return isActiveAndEnabled && AttackWeapon != null &&
                AttackWeapon.AttackType == WeaponAttackType.Melee &&
                AttackWeapon.SkillType != WeaponSkillType.PunchBarrage &&
                _renderer != null && _renderer.isActiveAndEnabled && ComboCount > 0;
        }

        private bool StartAttack(int step)
        {
            ApplyAttackRotation();
            if (step < 0 || step >= ComboCount ||
                !_renderer.TryPlayAnimation(ActiveComboAttacks[step], _animationLayer))
            {
                _combo.Reset();
                return false;
            }

            _damageCastPerformed = false;
            _hitEventKnown = false;
            _usesHitEvent = false;
            DamageCaster?.BeginAttack();
            ComboAttackStarted?.Invoke(step + 1);
            return true;
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (!_combo.IsAttacking)
                return;
            // A very short clip may finish between two Update calls.
            if (completed && CanAttack() && !_damageCastPerformed && (!_hitEventKnown || !_usesHitEvent))
                CastAttackDamage();
            DamageCaster?.CancelAttack();
            _combo.Complete(completed && CanAttack(), Time.time, _comboResetDelay);
        }

        private void CastAttackDamage()
        {
            if (!_combo.IsAttacking || _damageCastPerformed || !CanAttack())
                return;
            _damageCastPerformed = true;
            DamageCaster?.Cast();
        }
    }
}
