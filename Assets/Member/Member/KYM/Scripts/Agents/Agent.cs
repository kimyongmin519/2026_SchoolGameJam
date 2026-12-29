using GDH;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace Member.Member.KYM.Scripts.Agents
{
    public class Agent : ModuleOwner
    {
        protected HealthModule _healthModule;

        protected override void InitializeModules()
        {
            base.InitializeModules();
            _healthModule = GetModule<HealthModule>();
        }
    }
}