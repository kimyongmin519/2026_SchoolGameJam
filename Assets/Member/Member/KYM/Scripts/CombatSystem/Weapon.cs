using System;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WeaponFragmentModule), typeof(OverlapDamageCaster))]
    public class Weapon : ModuleOwner
    {
        [SerializeField] private WeaponDataSO _initialWeapon;
        [Tooltip("Prepare these weapons in Awake so their first change does not build fragment meshes.")]
        [SerializeField] private WeaponDataSO[] _preloadWeapons = Array.Empty<WeaponDataSO>();
        [SerializeField] private GameEventChannelSO _eventChannel;
        [SerializeField, Min(0.01f)] private float _changeDuration = 0.55f;
        [Tooltip("Allow primary attacks once this fraction of the weapon transformation is complete.")]
        [SerializeField, Range(0f, 1f)] private float _attackReadyProgress = 0.7f;

        private WeaponFragmentModule _visual;
        private PunchBarrageModule _punchBarrage;
        private PlayerRenderer _wielderRenderer;
        private GunAttackModule _gunAttack;
        protected OverlapDamageCaster DamageCaster { get; private set; }
        private WeaponDataSO _target;
        private WeaponDataSO _pending;
        private float _elapsed;

        public WeaponDataSO CurrentWeapon { get; private set; }
        public WeaponDataSO InitialWeapon => _initialWeapon;
        public bool IsChanging => _target != null;
        public float ChangeProgress => IsChanging ? Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _changeDuration)) : 1f;
        // The displayed weapon remains in transition; attacks already use the incoming weapon's data.
        public WeaponDataSO AttackWeapon => !IsChanging ? CurrentWeapon :
            _pending == null && ChangeProgress >= _attackReadyProgress ? _target : null;
        public virtual bool SupportsPrimaryAttack => AttackWeapon != null &&
            AttackWeapon.AttackType == WeaponAttackType.Projectile && _gunAttack != null;
        public virtual bool IsAttacking => _gunAttack != null && _gunAttack.IsAttacking;
        public event Action<WeaponDataSO, WeaponDataSO> Changed;

        protected override void Awake()
        {
            base.Awake();
            _visual = GetModule<WeaponFragmentModule>();
            _punchBarrage = GetModule<PunchBarrageModule>();
            _gunAttack = GetModule<GunAttackModule>();
            _wielderRenderer = GetComponentInParent<PlayerRenderer>();
            DamageCaster = GetModule<OverlapDamageCaster>();
            CurrentWeapon = _initialWeapon;
            _wielderRenderer?.SetIdleAnimation(CurrentWeapon != null ? CurrentWeapon.IdleAnimation : null);
            if (CurrentWeapon != null)
            {
                _visual.Show(CurrentWeapon);
                ApplyEquippedRotation();
                Prewarm(CurrentWeapon);
            }
            foreach (WeaponDataSO data in _preloadWeapons)
                Prewarm(data);
        }

        public void Prewarm(WeaponDataSO data)
        {
            if (_visual != null)
                _visual.Prewarm(data);
        }

        protected virtual void OnEnable()
        {
            _wielderRenderer?.SetIdleAnimation(CurrentWeapon != null ? CurrentWeapon.IdleAnimation : null);
            if (_eventChannel != null)
                _eventChannel.AddListener<WeaponChangeRequestedEvent>(HandleRequest);
        }

        protected virtual void OnDisable()
        {
            _gunAttack?.CancelAttack();
            DamageCaster?.CancelAttack();
            SetSkillHeld(false);
            if (_eventChannel != null)
                _eventChannel.RemoveListener<WeaponChangeRequestedEvent>(HandleRequest);

            _pending = null;
            if (IsChanging)
                CompleteChange();
            _wielderRenderer?.SetIdleAnimation(null);
        }

        private void HandleRequest(WeaponChangeRequestedEvent evt)
        {
            if (evt.Weapon == this)
                ChangeWeapon(evt.Data);
        }

        // Also callable from UnityEvents. While changing, the latest request wins.
        public void ChangeWeapon(WeaponDataSO data)
        {
            if (!isActiveAndEnabled || data == null || data.Sprite == null)
                return;

            if (IsChanging)
            {
                _pending = data == _target ? null : data;
                if (_pending != null)
                    OnWeaponChangeStarted();
                return;
            }

            if (data == CurrentWeapon)
                return;

            OnWeaponChangeStarted();
            SetSkillHeld(false);
            _target = data;
            _elapsed = 0f;
            _wielderRenderer?.SetIdleAnimation(data.IdleAnimation);
            if (!_visual.BeginTransition(data))
                CompleteChange();
        }

        public virtual bool TryAttack()
        {
            if (!SupportsPrimaryAttack || _gunAttack == null)
                return false;
            ApplyAttackRotation();
            return _gunAttack.TryAttack();
        }

        protected virtual void OnWeaponChangeStarted()
        {
            _gunAttack?.CancelAttack();
            DamageCaster?.CancelAttack();
        }

        // Input is forwarded by the wielder; the equipped data decides which skill is available.
        public void SetSkillHeld(bool held)
        {
            if (_punchBarrage != null)
                _punchBarrage.SetHeld(held && isActiveAndEnabled && !IsChanging &&
                    CurrentWeapon != null && CurrentWeapon.SkillType == WeaponSkillType.PunchBarrage);
        }

        protected virtual void Update()
        {
            if (!IsChanging)
                return;

            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _changeDuration));
            _visual.SetProgress(progress);
            if (progress >= 1f)
            {
                WeaponDataSO pending = _pending;
                _pending = null;
                CompleteChange();
                // A change listener may already have started another transition.
                if (pending != null && !IsChanging)
                    ChangeWeapon(pending);
            }
        }

        protected virtual void LateUpdate()
        {
            // Animator idle/default values may write this transform every frame.
            // Attack clips keep control while the wielder's animation lock is active.
            if (!IsChanging && (_wielderRenderer == null ||
                (!_wielderRenderer.IsPlayingAnimation && !_wielderRenderer.HasWeaponIdleAnimation)))
                ApplyEquippedRotation();
        }

        private void ApplyEquippedRotation()
        {
            if (CurrentWeapon != null)
                transform.localRotation = CurrentWeapon.EquippedLocalRotation;
        }

        protected void ApplyAttackRotation()
        {
            if (IsChanging && AttackWeapon != null)
                transform.localRotation = AttackWeapon.EquippedLocalRotation;
        }

        private void CompleteChange()
        {
            WeaponDataSO previous = CurrentWeapon;
            WeaponDataSO current = _target;
            CurrentWeapon = current;
            _target = null;
            _visual.Show(current);
            _wielderRenderer?.SetIdleAnimation(current != null ? current.IdleAnimation : null);
            if (_wielderRenderer == null || !_wielderRenderer.IsPlayingAnimation)
                ApplyEquippedRotation();
            Changed?.Invoke(previous, current);
            if (_eventChannel != null)
                _eventChannel.RaiseEvent(new WeaponChangedEvent(this, previous, current));
        }
    }
}
