using GGMLib.EventSystem;
using UnityEngine;

namespace KYM.AudioSystem
{
    public sealed class PlayBGMEvent : GameEvent
    {
        public AudioClip Clip { get; }
        public float BlendDuration { get; }
        public bool Loop { get; }
        public float Volume { get; }

        public PlayBGMEvent(AudioClip clip, float blendDuration = -1f, bool loop = true, float volume = 1f)
        {
            Clip = clip;
            BlendDuration = blendDuration;
            Loop = loop;
            Volume = volume;
        }
    }

    public sealed class StopBGMEvent : GameEvent
    {
        public float BlendDuration { get; }
        public StopBGMEvent(float blendDuration = -1f) => BlendDuration = blendDuration;
    }
}
