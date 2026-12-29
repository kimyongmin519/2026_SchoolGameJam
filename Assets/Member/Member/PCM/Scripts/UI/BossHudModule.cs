using System;
using GDH;
using GGMLib.ModuleSystems;
using KYM.Enemies.Bosses;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace PCM.UI
{
    [DisallowMultipleComponent]
    public sealed class BossHudModule : MonoBehaviour, IModule
    {
        public static BossHudModule Current { get; private set; }
        public static event Action<BossHudModule> Changed;

        [SerializeField] private string displayName;
        [SerializeField] private HealthModule healthSource;
        [SerializeField] private bool preferSceneBoss;

        public HealthModule Health { get; private set; }
        public string DisplayName { get; private set; }

        private bool _started;
        private HealthModule _fallbackHealth;
        private float _nextSearch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistration()
        {
            Current = null;
            Changed = null;
        }

        public void Initialize(ModuleOwner owner)
        {
            Health = healthSource ? healthSource : owner.GetModule<HealthModule>();
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? owner.name : displayName.Trim();
        }

        private void Start()
        {
            if (healthSource) Health = healthSource;
            if (string.IsNullOrWhiteSpace(DisplayName))
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? (transform.parent ? transform.parent.name : name) : displayName.Trim();

            _fallbackHealth = Health;
            if (preferSceneBoss) ResolveSceneBoss();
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

        private void Update()
        {
            if (!preferSceneBoss || (Health && Health != _fallbackHealth) ||
                Time.unscaledTime < _nextSearch) return;

            _nextSearch = Time.unscaledTime + .5f;
            if (ResolveSceneBoss()) Register();
        }

        private bool ResolveSceneBoss()
        {
            foreach (var boss in FindObjectsByType<Boss>())
            {
                if (boss.gameObject.scene != gameObject.scene || !boss.Health || boss.Health.IsDead)
                    continue;

                return UseBoss(boss.Health, boss.name);
            }

            // A test encounter can contain a BossEnemy object with only a health module.
            foreach (var candidate in FindObjectsByType<HealthModule>())
            {
                if (candidate.gameObject.scene != gameObject.scene || candidate.IsDead) continue;
                for (Transform root = candidate.transform; root; root = root.parent)
                {
                    if (string.Equals(root.name, "BossEnemy", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(root.name, "BossEnemy(Clone)", StringComparison.OrdinalIgnoreCase))
                        return UseBoss(candidate, root.name);
                }
            }
            return false;
        }

        private bool UseBoss(HealthModule source, string bossName)
        {
            if (Health == source) return false;
            Health = source;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? bossName : displayName.Trim();
            return true;
        }

        private void Register()
        {
            if (!Health) return;
            Current = this;
            Changed?.Invoke(this);
        }
    }
}
