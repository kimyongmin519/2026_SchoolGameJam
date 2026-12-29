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
        [SerializeField] private AnimParamSO _throwAnimation;
        [SerializeField, Min(0)] private int _animationLayer;

        private TextWeaponModule _weapon;
        private PlayerRenderer _renderer;
        private AgentTrigger _events;
        private Vector2 _direction;
        private bool _initialized;
        private bool _launching;
        private bool _launched;

        public bool IsThrowing { get; private set; }
        public bool IsBusy => IsThrowing;
        public event Action StateChanged;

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

        public bool TryThrow(Vector2 direction)
        {
            if (!_initialized || !isActiveAndEnabled || Time.timeScale <= 0f || IsBusy ||
                direction.sqrMagnitude < 0.0001f ||
                _weapon == null || !_weapon.isActiveAndEnabled || _weapon.IsUnarmed ||
                _renderer == null || !_renderer.isActiveAndEnabled ||
                (_renderer.IsPlayingAnimation && !_weapon.IsAttacking))
                return false;
            _weapon.CancelAttack();
            if (!_renderer.TryPlayAnimation(_throwAnimation, _animationLayer))
                return false;
            _launched = false;
            _direction = direction.normalized;
            IsThrowing = true;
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
                success = _weapon.LaunchWord(_direction, 1f, 1f);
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
        }

        private void ResetState()
        {
            IsThrowing = false;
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
