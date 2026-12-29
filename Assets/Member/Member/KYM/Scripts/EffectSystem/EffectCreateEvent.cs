using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using UnityEngine;

namespace KYM.EffectSystem
{
    public sealed class EffectCreateEvent : GameEvent
    {
        public PoolItemSO Effect { get; }
        public EffectPlayData Data { get; }

        public EffectCreateEvent(PoolItemSO effect, Vector3 position)
            : this(effect, new EffectPlayData(position, Quaternion.identity, Color.white))
        {
        }

        public EffectCreateEvent(PoolItemSO effect, EffectPlayData data)
        {
            Effect = effect;
            Data = data;
        }
    }
}
