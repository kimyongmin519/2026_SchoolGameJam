using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [DisallowMultipleComponent]
    public sealed class ScreenFeedbackManager : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private ScreenFeedback _hitFeedback;
        [Header("Player Damage Sound")]
        [SerializeField] private GameEventChannelSO _soundChannel;
        [SerializeField] private SoundClipSO _playerDamageSound;
        [Header("Player Damage Shake")]
        [SerializeField] private CameraShakeSettings _playerDamageShake = new CameraShakeSettings
        {
            Duration = 0.25f,
            PositionAmplitude = new Vector2(0.2f, 0.2f),
            RotationAmplitude = 1.2f,
            Frequency = 28f,
            UseUnscaledTime = true
        };

        private GameEventChannelSO _subscribedChannel;

        private void OnEnable()
        {
            Unsubscribe();
            _subscribedChannel = _screenFeedbackChannel;
            if (_subscribedChannel != null)
            {
                _subscribedChannel.AddListener<HitScreenFeedbackRequestedEvent>(HandleHitFeedbackRequested);
                _subscribedChannel.AddListener<PlayerDamagedScreenFeedbackRequestedEvent>(HandlePlayerDamaged);
            }
        }

        private void OnDisable()
        {
            if (_subscribedChannel != null)
                _subscribedChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
            Unsubscribe();
            StopHitFeedback();
        }

        private void Unsubscribe()
        {
            if (_subscribedChannel == null)
                return;

            _subscribedChannel.RemoveListener<HitScreenFeedbackRequestedEvent>(HandleHitFeedbackRequested);
            _subscribedChannel.RemoveListener<PlayerDamagedScreenFeedbackRequestedEvent>(HandlePlayerDamaged);
            _subscribedChannel = null;
        }

        private void HandleHitFeedbackRequested(HitScreenFeedbackRequestedEvent evt)
        {
            PlayHitFeedback();
        }

        private void HandlePlayerDamaged(PlayerDamagedScreenFeedbackRequestedEvent evt)
        {
            if (!isActiveAndEnabled)
                return;
            if (_subscribedChannel != null)
                _subscribedChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _playerDamageShake));
            if (_soundChannel != null && _playerDamageSound != null)
                _soundChannel.RaiseEvent(new PlaySoundEvent().Init(transform.position, _playerDamageSound));
        }

        public void PlayHitFeedback()
        {
            if (isActiveAndEnabled && _hitFeedback != null)
                _hitFeedback.CreateFeedback();
        }

        public void StopHitFeedback()
        {
            if (_hitFeedback != null)
                _hitFeedback.StopFeedback();
        }
    }
}
