using System;
using GDH;
using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace PCM.UI
{
    [DisallowMultipleComponent]
    public sealed class PlayerHudModule : MonoBehaviour, IModule
    {
        public static PlayerHudModule Current { get; private set; }
        public static event Action<PlayerHudModule> Changed;

        public HealthModule Health { get; private set; }
        public PlayerDashSkill Dash { get; private set; }

        private bool _started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistration()
        {
            Current = null;
            Changed = null;
        }

        public void Initialize(ModuleOwner owner)
        {
            Health = owner.GetModule<HealthModule>();
            Dash = owner.GetModule<PlayerDashSkill>();
        }

        private void Start()
        {
            _started = true;
            Register();
        }

        private void OnEnable()
        {
            if (_started) Register();
        }

        private void OnDisable()
        {
            if (Current != this) return;
            Current = null;
            Changed?.Invoke(null);
        }

        private void Register()
        {
            Current = this;
            Changed?.Invoke(this);
        }
    }
}
