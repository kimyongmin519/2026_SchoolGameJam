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

        protected override void OnPlayFeedback()
        {
            if (_screenFeedbackChannel == null)
            {
                Debug.LogWarning("Assign a screen feedback event channel to CameraShakeFeedbackEffect.", this);
                Stop();
                return;
            }

            if (_playingChannel != null && _playingChannel != _screenFeedbackChannel)
                OnStopFeedback();

            _playingChannel = _screenFeedbackChannel;
            _playingChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _settings));
        }

        protected override void OnStopFeedback()
        {
            if (_playingChannel == null)
                return;

            _playingChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
            _playingChannel = null;
        }
    }
}
