using GGMLib.ModuleSystems;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class VfxModule : MonoBehaviour, IModule
    {
        [Tooltip("A reusable effect on a child object of this module. No prefab is instantiated.")]
        [SerializeField] private SpriteAnimationEffect _swingEffect;

        private AgentTrigger _agentTrigger;

        public void Initialize(ModuleOwner owner)
        {
            Unsubscribe();
            _agentTrigger = owner.GetModule<AgentTrigger>();
            StopSwingEffect();
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            StopSwingEffect();
        }

        private void Subscribe()
        {
            if (_agentTrigger == null)
                return;

            _agentTrigger.OnAttackEvent -= PlaySwingEffect;
            _agentTrigger.OnAttackEvent += PlaySwingEffect;
        }

        private void Unsubscribe()
        {
            if (_agentTrigger != null)
                _agentTrigger.OnAttackEvent -= PlaySwingEffect;
        }

        // Also available to UnityEvents and other attack sources.
        public void PlaySwingEffect()
        {
            if (!isActiveAndEnabled)
                return;

            if (!HasChildEffect())
            {
                Debug.LogWarning("Assign a SpriteAnimationEffect on a child of VfxModule.", this);
                return;
            }

            _swingEffect.TryPlay();
        }

        public void StopSwingEffect()
        {
            if (HasChildEffect())
                _swingEffect.Stop();
        }

        private bool HasChildEffect()
        {
            return _swingEffect != null && _swingEffect.transform != transform &&
                _swingEffect.transform.IsChildOf(transform);
        }
    }
}
