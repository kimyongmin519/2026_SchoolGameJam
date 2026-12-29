using GGMLib.EventSystem;
using GGMLib.SoundSystem;

namespace KYM.AudioSystem
{
    public sealed class PlayBGMEvent : GameEvent
    {
        public SoundClipSO Clip { get; }
        public float BlendDuration { get; }

        public PlayBGMEvent(SoundClipSO clip, float blendDuration = -1f)
        {
            Clip = clip;
            BlendDuration = blendDuration;
        }
    }

    public sealed class StopBGMEvent : GameEvent
    {
        public float BlendDuration { get; }
        public StopBGMEvent(float blendDuration = -1f) => BlendDuration = blendDuration;
    }
}
