using System;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.SoundSystem;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerDashSkill : MonoBehaviour, IModule, IPlayerSkill
    {
        [SerializeField, Min(0.01f)] private float _distance = 3f;
        [SerializeField, Min(0.01f)] private float _duration = 0.15f;
        [Tooltip("Cooldown starts when the dash is used.")]
        [SerializeField, Min(0f)] private float _cooldown = 1f;
        [Header("사운드")]
        [SerializeField] private GameEventChannelSO _soundChannel;
        [SerializeField] private SoundClipSO _dashSound;

        private PlayerController _owner;
        private PlayerInputReader _input;
        private PlayerMovementModule _movement;
        private float _readyAt;
        private bool _wasUsable;
        private float _lastCooldownRemaining;

        public float Distance => _distance;
        public float Duration => _duration;
        public float CooldownDuration => _cooldown;
        public float CooldownRemaining => Mathf.Max(0f, _readyAt - Time.time);
        public float CooldownNormalized => _cooldown > 0f
            ? Mathf.Clamp01(CooldownRemaining / _cooldown) : 0f;
        public bool IsActive => _movement != null && _movement.IsDashing;
        public bool CanUse => isActiveAndEnabled && _owner != null && _owner.isActiveAndEnabled &&
            _input != null && _input.isActiveAndEnabled && _movement != null &&
            _movement.isActiveAndEnabled && !IsActive && CooldownRemaining <= 0f &&
            _input.MoveInput.sqrMagnitude > 0f && _distance > 0f && _duration > 0f;

        public event Action StateChanged;

        public void Initialize(ModuleOwner owner)
        {
            Unsubscribe();
            _owner = owner as PlayerController;
            _input = owner.GetComponent<PlayerInputReader>();
            _movement = owner.GetModule<PlayerMovementModule>();
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
            NotifyStateChanged();
        }

        private void Subscribe()
        {
            if (_movement == null)
                return;
            _movement.DashFinished -= NotifyStateChanged;
            _movement.DashFinished += NotifyStateChanged;
        }

        private void Unsubscribe()
        {
            if (_movement != null)
                _movement.DashFinished -= NotifyStateChanged;
        }

        public bool TryUse()
        {
            if (!CanUse)
                return false;

            Vector2 input = _input.MoveInput;
            float angle = Mathf.Round(Mathf.Atan2(input.y, input.x) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (!_movement.TryStartDash(direction, _distance, _duration))
                return false;

            _readyAt = Time.time + _cooldown;
            if (_soundChannel != null && _dashSound != null)
                _soundChannel.RaiseEvent(new PlaySoundEvent().Init(_owner.transform.position, _dashSound));
            NotifyStateChanged();
            return true;
        }

        public void Cancel()
        {
            if (IsActive)
                _movement.CancelDash();
        }

        private void Update()
        {
            if (_owner == null || !_owner.isActiveAndEnabled || _input == null || !_input.isActiveAndEnabled)
                Cancel();

            if (_wasUsable != CanUse || _lastCooldownRemaining != CooldownRemaining)
                NotifyStateChanged();
        }

        private void NotifyStateChanged()
        {
            _wasUsable = CanUse;
            _lastCooldownRemaining = CooldownRemaining;
            StateChanged?.Invoke();
        }

        private void OnDisable()
        {
            Cancel();
            Unsubscribe();
            NotifyStateChanged();
        }
    }
}
