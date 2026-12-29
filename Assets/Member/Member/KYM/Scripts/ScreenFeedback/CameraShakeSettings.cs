using System;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [Serializable]
    public struct CameraShakeSettings
    {
        [Min(0f)] public float Duration;
        [Tooltip("Maximum camera-local X/Y displacement in world units.")]
        public Vector2 PositionAmplitude;
        [Tooltip("Maximum Z rotation in degrees.")]
        [Min(0f)] public float RotationAmplitude;
        [Min(0f)] public float Frequency;
        [Tooltip("Keep shaking during hit stop or a paused time scale.")]
        public bool UseUnscaledTime;

        public static CameraShakeSettings Default => new CameraShakeSettings
        {
            Duration = 0.2f,
            PositionAmplitude = new Vector2(0.12f, 0.12f),
            RotationAmplitude = 1f,
            Frequency = 25f,
            UseUnscaledTime = true
        };
    }
}
