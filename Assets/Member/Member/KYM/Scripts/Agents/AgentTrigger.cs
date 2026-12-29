using System;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace Member.Member.KYM.Scripts.Agents
{
    public class AgentTrigger : MonoBehaviour, IModule
    {
        private ModuleOwner _owner;
        public event Action OnAnimationEndEvent;
        public event Action OnAttackEvent;
        public event Action OnComboWindowOpenEvent;
        public event Action OnThrowEvent;
        
        public void Initialize(ModuleOwner owner)
        {
            _owner = owner;
        }

        public void AnimationEndTrigger()
            => OnAnimationEndEvent?.Invoke();
        public void AttackEventTrigger()
            => OnAttackEvent?.Invoke();

        public void ComboWindowOpenTrigger()
            => OnComboWindowOpenEvent?.Invoke();

        public void ThrowEventTrigger()
            => OnThrowEvent?.Invoke();
    }
}
