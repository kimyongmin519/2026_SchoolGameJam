using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    /// <summary>Extend this for vignette, flash, or other effects backed by their own managers.</summary>
    [RequireComponent(typeof(ScreenFeedback))]
    public abstract class ScreenFeedbackEffect : MonoBehaviour
    {
        public abstract void PlayEffect();
        public abstract void StopEffect();

        protected virtual void OnDisable()
        {
            StopEffect();
        }
    }
}
