using System;
using GGMLib.AnimateSystem;
using GGMLib.ModuleSystems;
using KYM.Players;
using Member.Member.KYM.Scripts.Agents;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextWeaponModule))]
    public class WordThrowModule : MonoBehaviour, IModule
    {
        [SerializeField] private AnimParamSO _chargeAnimation;
        [SerializeField] private AnimParamSO _throwAnimation;
        [SerializeField, Min(0.01f)] private float _chargeDuration = 1f;
        [SerializeField, Min(1f)] private float _maxDamageMultiplier = 2f;
        [SerializeField, Min(1f)] private float _maxSpeedMultiplier = 1.5f;
        [SerializeField, Min(0)] private int _animationLayer;

        private TextWeaponModule _weapon;
        private PlayerRenderer _renderer;
        private AgentTrigger _events;
        private float _chargeStartedAt;
        private float _releasedCharge;
        private float _lastCharge;
        private Vector2 _direction;
        private bool _initialized;
        private bool _launching;
        private bool _launched;

        public bool IsCharging { get; private set; }
        public bool IsThrowing { get; private set; }
        public bool IsBusy => IsCharging || IsThrowing;
        public float ChargeNormalized => IsCharging
            ? Mathf.Clamp01((Time.time - _chargeStartedAt) / Mathf.Max(0.01f, _chargeDuration))
            : IsThrowing ? _releasedCharge : 0f;
        public event Action StateChanged;
        public event Action<float> ChargeChanged;

        public void Initialize(ModuleOwner owner)
        {
            if (_initialized)
                return;
            _initialized = true;
            _weapon = GetComponent<TextWeaponModule>();
            _renderer = GetComponentInParent<PlayerRenderer>();
            if (_renderer != null)
                _events = _renderer.GetComponent<AgentTrigger>();
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void Start()
        {
            if (!_initialized)
                Initialize(GetComponentInParent<ModuleOwner>());
        }

        private void OnEnable()
        {
            if (_initialized)
                Subscribe();
        }

        private void Subscribe()
        {
            Unsubscribe();
            if (_weapon != null)
                _weapon.InventoryChanged += HandleInventoryChanged;
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished += HandleAnimationFinished;
            if (_events != null)
                _events.OnThrowEvent += Launch;
        }

        private void Unsubscribe()
        {
            if (_weapon != null)
                _weapon.InventoryChanged -= HandleInventoryChanged;
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished -= HandleAnimationFinished;
            if (_events != null)
                _events.OnThrowEvent -= Launch;
        }

        public bool TryBeginCharge()
        {
            if (!_initialized || !isActiveAndEnabled || Time.timeScale <= 0f || IsBusy ||
                _weapon == null || !_weapon.isActiveAndEnabled || _weapon.IsUnarmed ||
                _renderer == null || !_renderer.isActiveAndEnabled ||
                (_renderer.IsPlayingAnimation && !_weapon.IsAttacking))
                return false;
            _weapon.CancelAttack();
            if (!_renderer.TryPlayHeldAnimation(_chargeAnimation, _animationLayer))
                return false;
            _chargeStartedAt = Time.time;
            _lastCharge = 0f;
            _launched = false;
            IsCharging = true;
            ChargeChanged?.Invoke(0f);
            StateChanged?.Invoke();
            return true;
        }

        public bool TryRelease(Vector2 direction)
        {
            if (!IsCharging)
                return false;
            if (Time.timeScale <= 0f || direction.sqrMagnitude < 0.0001f)
            {
                Cancel();
                return false;
            }
            _releasedCharge = ChargeNormalized;
            _direction = direction.normalized;
            IsCharging = false;
            IsThrowing = true;
            if (!_renderer.TryContinueAnimation(_throwAnimation, _animationLayer))
            {
                Cancel();
                return false;
            }
            ChargeChanged?.Invoke(_releasedCharge);
            StateChanged?.Invoke();
            return true;
        }

        private void Launch()
        {
            if (!IsThrowing || _launched || Time.timeScale <= 0f)
                return;
            _launched = true;
            bool success;
            _launching = true;
            try
            {
                success = _weapon.LaunchWord(_direction,
                    Mathf.Lerp(1f, _maxDamageMultiplier, _releasedCharge),
                    Mathf.Lerp(1f, _maxSpeedMultiplier, _releasedCharge));
            }
            finally
            {
                _launching = false;
            }
            if (!success)
                Cancel();
        }

        private void HandleInventoryChanged()
        {
            if (!_launching)
                Cancel();
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (IsBusy)
                ResetState();
        }

        private void Update()
        {
            if (!IsBusy)
                return;
            if (_weapon == null || !_weapon.isActiveAndEnabled ||
                _renderer == null || !_renderer.isActiveAndEnabled)
            {
                Cancel();
                return;
            }
            float charge = ChargeNormalized;
            if (IsCharging && !Mathf.Approximately(charge, _lastCharge))
            {
                _lastCharge = charge;
                ChargeChanged?.Invoke(charge);
            }
        }

        private void ResetState()
        {
            IsCharging = false;
            IsThrowing = false;
            _releasedCharge = 0f;
            _lastCharge = 0f;
            ChargeChanged?.Invoke(0f);
            StateChanged?.Invoke();
        }

        public void Cancel()
        {
            if (!IsBusy)
                return;
            ResetState();
            if (_renderer != null)
                _renderer.CancelAnimationPlayback();
        }

        private void OnDisable()
        {
            Cancel();
            Unsubscribe();
        }
    }
}
