using System.Collections.Generic;
using GGMLib.EventSystem;
using Unity.Cinemachine;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    /// <summary>Attach to the Cinemachine camera, not the output Camera/Brain.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineCamera))]
    [AddComponentMenu("KYM/Screen Feedback/Camera Shake Manager")]
    public sealed class CameraShakeManager : CinemachineExtension
    {
        private sealed class ActiveShake
        {
            public Object Source;
            public CameraShakeSettings Settings;
            public float Elapsed;
            public float Seed;
        }

        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [Tooltip("Maximum combined displacement when multiple effects overlap.")]
        [SerializeField, Min(0f)] private float _maxPositionOffset = 0.5f;
        [SerializeField, Min(0f)] private float _maxRotationOffset = 5f;

        private readonly List<ActiveShake> _shakes = new List<ActiveShake>();
        private GameEventChannelSO _subscribedChannel;
        private Vector3 _positionOffset;
        private float _rotationOffset;

        public int ActiveShakeCount => _shakes.Count;

        protected override void OnEnable()
        {
            base.OnEnable();
            Unsubscribe();
            _subscribedChannel = _screenFeedbackChannel;
            if (_subscribedChannel == null)
                return;

            _subscribedChannel.AddListener<CameraShakeRequestedEvent>(HandleShakeRequested);
            _subscribedChannel.AddListener<CameraShakeStoppedEvent>(HandleShakeStopped);
        }

        private void OnDisable()
        {
            Unsubscribe();
            StopAllShakes();
        }

        protected override void OnDestroy()
        {
            Unsubscribe();
            base.OnDestroy();
        }

        private void Unsubscribe()
        {
            if (_subscribedChannel == null)
                return;

            _subscribedChannel.RemoveListener<CameraShakeRequestedEvent>(HandleShakeRequested);
            _subscribedChannel.RemoveListener<CameraShakeStoppedEvent>(HandleShakeStopped);
            _subscribedChannel = null;
        }

        private void HandleShakeRequested(CameraShakeRequestedEvent evt)
        {
            Shake(evt.Source, evt.Settings);
        }

        private void HandleShakeStopped(CameraShakeStoppedEvent evt)
        {
            StopShake(evt.Source);
        }

        /// <summary>Replaying the same source restarts it; different sources overlap.</summary>
        public void Shake(Object source, CameraShakeSettings settings)
        {
            if (!isActiveAndEnabled || source == null)
                return;

            StopShake(source);
            if (settings.Duration <= 0f)
                return;

            _shakes.Add(new ActiveShake
            {
                Source = source,
                Settings = settings,
                //Seed = (source.GetInstanceID() & 0xffff) * 0.0137f
            });
            SampleOffsets();
        }

        public void StopShake(Object source)
        {
            for (int i = _shakes.Count - 1; i >= 0; i--)
            {
                if (_shakes[i].Source == source)
                    _shakes.RemoveAt(i);
            }
            SampleOffsets();
        }

        public void StopAllShakes()
        {
            _shakes.Clear();
            _positionOffset = Vector3.zero;
            _rotationOffset = 0f;
        }

        private void Update()
        {
            AdvanceShakes(Time.deltaTime, Time.unscaledDeltaTime);
        }

        private void AdvanceShakes(float deltaTime, float unscaledDeltaTime)
        {
            for (int i = _shakes.Count - 1; i >= 0; i--)
            {
                ActiveShake shake = _shakes[i];
                shake.Elapsed += Mathf.Max(0f, shake.Settings.UseUnscaledTime ? unscaledDeltaTime : deltaTime);
                if (shake.Source == null || shake.Elapsed >= shake.Settings.Duration)
                    _shakes.RemoveAt(i);
            }
            SampleOffsets();
        }

        private void SampleOffsets()
        {
            _positionOffset = Vector3.zero;
            _rotationOffset = 0f;
            foreach (ActiveShake shake in _shakes)
            {
                float decay = 1f - Mathf.Clamp01(shake.Elapsed / shake.Settings.Duration);
                float phase = shake.Elapsed * Mathf.Max(0f, shake.Settings.Frequency);
                _positionOffset.x += Noise(shake.Seed, phase) * Mathf.Abs(shake.Settings.PositionAmplitude.x) * decay;
                _positionOffset.y += Noise(shake.Seed + 31.7f, phase) * Mathf.Abs(shake.Settings.PositionAmplitude.y) * decay;
                _rotationOffset += Noise(shake.Seed + 73.1f, phase) * Mathf.Max(0f, shake.Settings.RotationAmplitude) * decay;
            }
            _positionOffset = Vector3.ClampMagnitude(_positionOffset, Mathf.Max(0f, _maxPositionOffset));
            float rotationLimit = Mathf.Max(0f, _maxRotationOffset);
            _rotationOffset = Mathf.Clamp(_rotationOffset, -rotationLimit, rotationLimit);
        }

        private static float Noise(float seed, float phase)
        {
            return Mathf.Clamp(Mathf.PerlinNoise(seed, phase) * 2f - 1f, -1f, 1f);
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (!isActiveAndEnabled || stage != CinemachineCore.Stage.Noise)
                return;

            // State corrections leave the tracking transform and its baseline untouched.
            state.PositionCorrection += state.GetCorrectedOrientation() * _positionOffset;
            state.OrientationCorrection *= Quaternion.AngleAxis(_rotationOffset, Vector3.forward);
        }
    }
}
