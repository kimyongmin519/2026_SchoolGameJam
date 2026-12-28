using GGMLib.EventSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [DisallowMultipleComponent]
    public sealed class ScreenFeedbackManager : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private ScreenFeedback _hitFeedback;

        private GameEventChannelSO _subscribedChannel;

        private void OnEnable()
        {
            Unsubscribe();
            _subscribedChannel = _screenFeedbackChannel;
            if (_subscribedChannel != null)
                _subscribedChannel.AddListener<HitScreenFeedbackRequestedEvent>(HandleHitFeedbackRequested);
        }

        private void OnDisable()
        {
            Unsubscribe();
            StopHitFeedback();
        }

        private void Unsubscribe()
        {
            if (_subscribedChannel == null)
                return;

            _subscribedChannel.RemoveListener<HitScreenFeedbackRequestedEvent>(HandleHitFeedbackRequested);
            _subscribedChannel = null;
        }

        private void HandleHitFeedbackRequested(HitScreenFeedbackRequestedEvent evt)
        {
            PlayHitFeedback();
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
