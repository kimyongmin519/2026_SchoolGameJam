using GGMLib.EventSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [DisallowMultipleComponent]
    public sealed class CameraShakeFeedbackEffect : ScreenFeedbackEffect
    {
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private CameraShakeSettings _settings = CameraShakeSettings.Default;

        private GameEventChannelSO _playingChannel;

        public override void PlayEffect()
        {
            if (!isActiveAndEnabled)
                return;

            if (_screenFeedbackChannel == null)
            {
                Debug.LogWarning("Assign a screen feedback event channel to CameraShakeFeedbackEffect.", this);
                return;
            }

            if (_playingChannel != null && _playingChannel != _screenFeedbackChannel)
                StopEffect();

            _playingChannel = _screenFeedbackChannel;
            _playingChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _settings));
        }

        public override void StopEffect()
        {
            if (_playingChannel == null)
                return;

            _playingChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
            _playingChannel = null;
        }
    }
}
