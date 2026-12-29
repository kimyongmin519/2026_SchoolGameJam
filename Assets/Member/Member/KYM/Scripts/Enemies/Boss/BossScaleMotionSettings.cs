using System;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [Serializable]
    public struct BossScaleMotionSettings
    {
        [Range(0f, 0.9f)] public float Strength;
        [Min(0.01f)] public float Duration;
        [Min(1)] public int Vibrato;
        [Range(0f, 1f)] public float Elasticity;

        public static BossScaleMotionSettings Punch => new BossScaleMotionSettings
            { Strength = 0.2f, Duration = 0.35f, Vibrato = 5, Elasticity = 0.5f };
        public static BossScaleMotionSettings Reflection => new BossScaleMotionSettings
            { Strength = 0.25f, Duration = 0.3f, Vibrato = 5, Elasticity = 0.5f };
        public static BossScaleMotionSettings Impact => new BossScaleMotionSettings
            { Strength = 0.5f, Duration = 0.45f, Vibrato = 6, Elasticity = 0.6f };
    }
}
