using GGMLib.EventSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    public sealed class ResultHitStopRequestedEvent : GameEvent { }

    [DisallowMultipleComponent]
    public sealed class HitStopManager : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField, Min(0f)] private float _reflectionDuration = 0.08f;

        private GameEventChannelSO _subscribedChannel;
        private float _remaining;
        private float _previousTimeScale;
        private bool _isStopping;

        private void OnEnable()
        {
            _subscribedChannel = _screenFeedbackChannel;
            if (_subscribedChannel != null)
            {
                _subscribedChannel.AddListener<ProjectileReflectedScreenFeedbackRequestedEvent>(HandleReflection);
                _subscribedChannel.AddListener<ResultHitStopRequestedEvent>(HandleResult);
            }
        }

        private void HandleReflection(ProjectileReflectedScreenFeedbackRequestedEvent evt)
        {
            PlayHitStop();
        }

        public const float ResultDuration = 3f;

        private void HandleResult(ResultHitStopRequestedEvent evt) => PlayHitStop(ResultDuration);

        public void PlayHitStop() => PlayHitStop(_reflectionDuration);

        private void PlayHitStop(float duration)
        {
            if (!isActiveAndEnabled || duration <= 0f)
                return;
            if (_isStopping)
            {
                _remaining = Mathf.Max(_remaining, duration);
                return;
            }
            // Never take ownership of a pause that was already active.
            if (Time.timeScale <= 0f)
                return;
            _previousTimeScale = Time.timeScale;
            _remaining = duration;
            _isStopping = true;
            Time.timeScale = 0f;
        }

        private void Update()
        {
            if (!_isStopping)
                return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f)
                StopHitStop();
        }

        public void StopHitStop()
        {
            if (!_isStopping)
                return;
            _isStopping = false;
            _remaining = 0f;
            if (Time.timeScale == 0f)
                Time.timeScale = _previousTimeScale;
        }

        private void OnDisable()
        {
            if (_subscribedChannel != null)
            {
                _subscribedChannel.RemoveListener<ProjectileReflectedScreenFeedbackRequestedEvent>(HandleReflection);
                _subscribedChannel.RemoveListener<ResultHitStopRequestedEvent>(HandleResult);
            }
            _subscribedChannel = null;
            StopHitStop();
        }
    }
}
