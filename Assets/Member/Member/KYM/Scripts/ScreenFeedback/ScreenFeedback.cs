using GGMLib.CoreLibrary;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    /// <summary>Plays the screen effect components on this GameObject through FeedbackPlayer.</summary>
    [DisallowMultipleComponent]
    public sealed class ScreenFeedback : AbstractFeedback
    {
        private ScreenFeedbackEffect[] _effects;

        private void Awake()
        {
            _effects = GetComponents<ScreenFeedbackEffect>();
        }

        public override void CreateFeedback()
        {
            if (!isActiveAndEnabled)
                return;

            // Refresh so effects added at runtime are also included.
            _effects = GetComponents<ScreenFeedbackEffect>();
            foreach (ScreenFeedbackEffect effect in _effects)
            {
                if (effect.isActiveAndEnabled)
                    effect.PlayEffect();
            }
        }

        public override void StopFeedback()
        {
            if (_effects == null)
                return;

            foreach (ScreenFeedbackEffect effect in _effects)
            {
                if (effect != null)
                    effect.StopEffect();
            }
        }

        private void OnDisable()
        {
            StopFeedback();
        }
    }
}
