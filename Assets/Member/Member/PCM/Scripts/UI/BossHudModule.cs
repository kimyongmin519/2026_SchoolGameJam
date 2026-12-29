using System;
using System.Collections.Generic;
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
        [SerializeField] private Sprite portrait;
        [SerializeField] private HealthModule healthSource;
        [SerializeField] private bool preferSceneBoss;

        [Header("Death Result Progress")]
        [SerializeField, Range(0f, 1f)] private float[] phaseBoundaries = Array.Empty<float>();

        private int reportedPhase = -1;
        private int reportedPhaseCount;
        private float reportedProgress;
        private bool warned;

        public HealthModule Health { get; private set; }
        public string DisplayName { get; private set; }
        public Sprite Portrait => portrait;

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
            reportedPhase = -1;
            warned = false;
            Health = source;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? bossName : displayName.Trim();
            return true;
        }

        public bool HasValidPhaseBoundaries()
        {
            float previous = 0f;
            foreach (float boundary in phaseBoundaries)
            {
                if (!(boundary > previous && boundary < 1f)) return false;
                previous = boundary;
            }
            return true;
        }

        public float[] CopyValidPhaseBoundaries()
        {
            var ordered = new SortedSet<float>();
            foreach (float boundary in phaseBoundaries)
                if (boundary > 0f && boundary < 1f) ordered.Add(boundary);

            var copy = new float[ordered.Count];
            ordered.CopyTo(copy);
            return copy;
        }

        private void OnValidate()
        {
            if (!HasValidPhaseBoundaries())
                Debug.LogWarning("Phase Boundaries must be strictly increasing and inside (0, 1).", this);
        }

        // The encounter reports zero-based phase indices and progress within that phase.
        public void ReportPhaseProgress(int phaseIndex, int phaseCount, float phaseProgress)
        {
            if (phaseIndex < 0 || phaseIndex >= phaseCount || float.IsNaN(phaseProgress))
                throw new ArgumentOutOfRangeException(nameof(phaseIndex), "Invalid boss phase progress.");

            reportedPhase = phaseIndex;
            reportedPhaseCount = phaseCount;
            reportedProgress = Mathf.Clamp01(phaseProgress);
        }

        public bool TryCaptureProgress(out BossProgressSnapshot snapshot)
        {
            snapshot = default;
            if (!Health) return false;

            float[] boundaries = CopyValidPhaseBoundaries();
            float progress = Health.MaxHealth > 0f
                ? Mathf.Clamp01(1f - Health.CurrentHealth / Health.MaxHealth)
                : 0f;
            int phaseCount = boundaries.Length + 1;
            bool mapped = reportedPhase >= 0 && reportedPhaseCount == phaseCount;
            if (mapped)
            {
                float start = reportedPhase == 0 ? 0f : boundaries[reportedPhase - 1];
                float end = reportedPhase == boundaries.Length ? 1f : boundaries[reportedPhase];
                progress = Mathf.Lerp(start, end, reportedProgress);
            }
            else if (phaseCount > 1 || reportedPhase >= 0)
            {
                WarnAboutPhaseCount(reportedPhase >= 0 ? reportedPhaseCount : 0);
            }

            snapshot = new BossProgressSnapshot(DisplayName, progress, boundaries, mapped || phaseCount == 1);
            return true;
        }

        private void WarnAboutPhaseCount(int actualCount)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning(actualCount == 0
                ? "This boss has Phase Boundaries but no combat phase progress reports. The death result uses boss HP."
                : $"Reported phase count ({actualCount}) differs from the configured phase count. The death result uses boss HP.",
                this);
        }

        private void Register()
        {
            if (!Health) return;
            if (preferSceneBoss && Current && !Current.preferSceneBoss && Current.Health && !Current.Health.IsDead) return;
            Current = this;
            Changed?.Invoke(this);
        }
    }

    public readonly struct BossProgressSnapshot
    {
        public string BossName { get; }
        public float Progress { get; }
        public IReadOnlyList<float> Boundaries { get; }
        public bool HasPhaseProgress { get; }

        internal BossProgressSnapshot(string bossName, float progress, float[] boundaries, bool hasPhaseProgress)
        {
            BossName = bossName;
            Progress = progress;
            Boundaries = Array.AsReadOnly(boundaries);
            HasPhaseProgress = hasPhaseProgress;
        }
    }
}
