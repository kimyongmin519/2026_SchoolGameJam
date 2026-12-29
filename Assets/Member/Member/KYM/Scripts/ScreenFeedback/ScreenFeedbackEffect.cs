using KYM.EffectSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    /// <summary>Extend this for vignette, flash, or other effects backed by their own managers.</summary>
    [RequireComponent(typeof(ScreenFeedback))]
    public abstract class ScreenFeedbackEffect : PooledEffect
    {
        public void PlayEffect()
        {
            if (IsPlaying)
                Stop();
            Play(new EffectPlayData(transform.position, transform.rotation, Color.white));
        }

        public void StopEffect()
        {
            Stop();
        }

        protected sealed override void OnPlay(EffectPlayData data) => OnPlayFeedback();
        protected sealed override void OnStop() => OnStopFeedback();

        protected abstract void OnPlayFeedback();
        protected abstract void OnStopFeedback();
    }
}
