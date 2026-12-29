using System;
using GGMLib.ObjectPool.Runtime;
using UnityEngine;

namespace KYM.EffectSystem
{
    [DisallowMultipleComponent]
    public abstract class PooledEffect : AbstractMonoPoolable, IEffect
    {
        public event Action<IEffect> Completed;
        public bool IsPlaying { get; private set; }

        public void Play(EffectPlayData data)
        {
            if (IsPlaying || !isActiveAndEnabled)
                return;

            transform.SetPositionAndRotation(data.Position, data.Rotation);
            IsPlaying = true;
            OnPlay(data);
        }

        public void Stop()
        {
            if (!IsPlaying)
                return;

            // Clear first: returning to the pool disables this component again.
            IsPlaying = false;
            OnStop();
            Completed?.Invoke(this);
        }

        protected abstract void OnPlay(EffectPlayData data);
        protected abstract void OnStop();

        protected virtual void OnDisable()
        {
            Stop();
        }
    }
}
