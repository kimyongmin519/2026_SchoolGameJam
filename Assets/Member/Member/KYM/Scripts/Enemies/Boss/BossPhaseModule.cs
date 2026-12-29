using System;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.SoundSystem;
using UnityEngine;
using KYM.AudioSystem;
using Boss = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    public class BossPhaseModule : MonoBehaviour, IModule, IAfterInitModule
    {
        [SerializeField, Range(0.01f, 0.99f)] private float _phaseTwoHealthRatio = 0.5f;
        [SerializeField] private string _transitionAnimation = "Base Layer.SpikeBurst";
        [SerializeField, Min(0.1f)] private float _transitionTimeout = 5f;
        [SerializeField, Min(0.1f)] private float _shakeBlendDuration = 0.8f;
        [SerializeField, Min(0f)] private float _colorBlendDuration = 1.5f;
        [SerializeField] private GameEventChannelSO _bgmChannel;
        [SerializeField] private SoundClipSO _phaseTwoBgm;
        [SerializeField, Min(0f)] private float _phaseTwoBgmBlendDuration = 1.5f;

        private Boss _owner;
        private BossRenderer _renderer;
        private GDH.HealthModule _subscribedHealth;
        private bool _pending;
        private float _elapsed;
        public int CurrentPhase { get; private set; } = 1;
        public bool IsTransitioning { get; private set; }
        public event Action<int> PhaseChanged;

        public void Initialize(ModuleOwner owner) => _owner = owner as Boss;
        public void AfterInit()
        {
            _renderer = _owner.GetModule<BossRenderer>();
            Subscribe();
        }
        private void OnEnable() => Subscribe();
        private void Subscribe()
        {
            if (!isActiveAndEnabled || _owner == null || _owner.Health == null || _subscribedHealth != null)
                return;
            _subscribedHealth = _owner.Health;
            _subscribedHealth.OnHealthChanged += OnHealthChanged;
            OnHealthChanged(_subscribedHealth.CurrentHealth, _subscribedHealth.MaxHealth);
        }
        private void OnHealthChanged(float current, float maximum)
        {
            if (CurrentPhase == 1 && current > 0f && current <= maximum * _phaseTwoHealthRatio)
                _pending = true;
        }
        internal void Tick(float deltaTime)
        {
            if (!isActiveAndEnabled || _owner == null || _owner.Health.IsDead)
                return;
            if (_pending && CurrentPhase == 1)
            {
                _pending = false;
                CurrentPhase = 2;
                IsTransitioning = true;
                _elapsed = 0f;
                _renderer?.SetPhaseTwoShake(0f);
                _owner.BeginPhaseTransition();
                _renderer?.SetPhaseTwo(true);
                _renderer?.SetPhaseTwoColorBlend(0f);
                if (_bgmChannel != null && _phaseTwoBgm != null)
                    _bgmChannel.RaiseEvent(new PlayBGMEvent(_phaseTwoBgm, _phaseTwoBgmBlendDuration));
                if (_owner.Health.IsDead || !_owner.isActiveAndEnabled)
                {
                    CancelTransition();
                    return;
                }
                if (_renderer != null)
                {
                    _renderer.AnimationFinished += FinishTransition;
                    if (!_renderer.TryPlay(_transitionAnimation, true))
                        FinishTransition();
                }
                else
                    FinishTransition();
                PhaseChanged?.Invoke(CurrentPhase);
            }
            if (IsTransitioning)
            {
                _elapsed += Mathf.Max(0f, deltaTime);
                _renderer?.SetPhaseTwoShake(_elapsed / _shakeBlendDuration);
                _renderer?.SetPhaseTwoColorBlend(_colorBlendDuration > 0f ? _elapsed / _colorBlendDuration : 1f);
                if (_elapsed >= _transitionTimeout)
                    CancelTransition();
            }
        }
        private void FinishTransition()
        {
            if (_renderer != null)
            {
                _renderer.AnimationFinished -= FinishTransition;
                if (IsTransitioning)
                {
                    _renderer.SetPhaseTwoShake(1f);
                    _renderer.SetPhaseTwoColorBlend(1f);
                }
            }
            IsTransitioning = false;
        }
        internal void CancelTransition()
        {
            bool wasTransitioning = IsTransitioning;
            FinishTransition();
            _pending = false;
            if (wasTransitioning && _renderer != null)
            {
                _renderer.Stop();
                _renderer.StopPhaseTwoShake();
            }
        }
        public void ResetPhase()
        {
            CancelTransition();
            CurrentPhase = 1;
            _renderer?.SetPhaseTwo(false);
            if (_owner != null && _owner.Health != null)
                OnHealthChanged(_owner.Health.CurrentHealth, _owner.Health.MaxHealth);
        }
        private void OnDisable()
        {
            if (_subscribedHealth != null)
                _subscribedHealth.OnHealthChanged -= OnHealthChanged;
            _subscribedHealth = null;
            CancelTransition();
        }
    }
}
