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
        public event Action OnTrailStartEvent;
        public event Action OnTrailEndEvent;
        public event Action<int> OnSoundEvent;
        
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

        public void TrailStartTrigger()
            => OnTrailStartEvent?.Invoke();

        public void TrailEndTrigger()
            => OnTrailEndEvent?.Invoke();

        public void SoundEventTrigger(int soundIndex)
            => OnSoundEvent?.Invoke(soundIndex);
    }
}
