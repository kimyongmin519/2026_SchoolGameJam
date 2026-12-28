using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class AnimationSkillModule : MonoBehaviour, IModule
    {
        [Tooltip("Animator state path, for example: Base Layer.Attack. This is not the clip name.")]
        [SerializeField] private string _stateName = "Base Layer.Attack";
        [SerializeField, Min(0)] private int _layerIndex = 0;

        private PlayerRenderer _renderer;

        public bool IsUsingSkill => _renderer != null && _renderer.IsPlayingAnimation;

        public void Initialize(ModuleOwner owner)
        {
            _renderer = owner.GetModule<PlayerRenderer>();
        }

        // Can also be connected directly to a UnityEvent in the Inspector.
        public void UseSkill()
        {
            TryUse();
        }

        /// <summary>Starts the skill only when no other skill animation is playing.</summary>
        public bool TryUse()
        {
            if (!isActiveAndEnabled)
                return false;

            if (_renderer == null)
            {
                Debug.LogWarning("Animation skills require a PlayerRenderer module.", this);
                return false;
            }

            return _renderer.TryPlayAnimation(_stateName, _layerIndex);
        }
    }
}
