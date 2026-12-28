using System;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace Member.Member.KYM.Scripts.CoreSystem.Animator
{
    public class AgentTrigger : MonoBehaviour, IModule
    {
        private ModuleOwner _owner;
        public event Action OnAnimationEndEvent;
        public event Action OnAttackEvent;
        
        public void Initialize(ModuleOwner owner)
        {
            _owner = owner;
        }

        public void AnimationEndTrigger()
            => OnAnimationEndEvent?.Invoke();
        public void AttackEventTrigger()
            => OnAttackEvent?.Invoke();
    }
}