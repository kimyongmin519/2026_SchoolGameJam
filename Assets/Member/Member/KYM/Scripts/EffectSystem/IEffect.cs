using System;
using GGMLib.ObjectPool.Runtime;

namespace KYM.EffectSystem
{
    public interface IEffect : IPoolable
    {
        event Action<IEffect> Completed;
        bool IsPlaying { get; }
        void Play(EffectPlayData data);
        void Stop();
    }
}
