using GGMLib.EventSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    public sealed class CameraShakeRequestedEvent : GameEvent
    {
        public Object Source { get; }
        public CameraShakeSettings Settings { get; }

        public CameraShakeRequestedEvent(Object source, CameraShakeSettings settings)
        {
            Source = source;
            Settings = settings;
        }
    }

    public sealed class CameraShakeStoppedEvent : GameEvent
    {
        public Object Source { get; }

        public CameraShakeStoppedEvent(Object source)
        {
            Source = source;
        }
    }
}
