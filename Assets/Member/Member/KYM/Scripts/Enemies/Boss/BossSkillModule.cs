using System;
using System.Linq;
using GGMLib.ModuleSystems;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    public class BossSkillModule : MonoBehaviour, IModule
    {
        [Tooltip("List order is used in rotation. An empty list discovers child skills once during initialization.")]
        [SerializeField] private BossSkill[] _skills = Array.Empty<BossSkill>();

        private Boss _owner;
        private int _nextIndex;
        private BossWordBarrageSkill _backgroundBarrage;

        public event Action<BossSkill> SkillStarted;
        public event Action<BossSkill> SkillFinished;
        public BossSkill Current { get; private set; }
        public bool IsRunning => Current != null && Current.IsRunning;
        public float Recovery { get; private set; }
        public BossWordBarrageSkill BackgroundBarrage => _backgroundBarrage;

        public void Initialize(ModuleOwner owner)
        {
            _owner = owner as Boss;
            if (_skills == null || _skills.Length == 0)
                _skills = owner.GetComponentsInChildren<BossSkill>(true);
            _skills = _skills.Where(skill => skill != null &&
                skill.GetComponentInParent<Boss>() == _owner).Distinct().ToArray();
            foreach (BossSkill skill in _skills)
                skill.Initialize(_owner);
        }

        private bool IsReady(BossSkill skill)
        {
            return isActiveAndEnabled && skill != null &&
                (_backgroundBarrage == null || !_backgroundBarrage.IsRunning ||
                    skill is BossHalfArenaSweepSkill || skill is BossClapSkill) &&
                skill.GetComponentInParent<Boss>() == _owner && skill.CanUse(_owner);
        }

        public bool HasReadySkill()
        {
            foreach (BossSkill skill in _skills)
                if (IsReady(skill))
                    return true;
            return false;
        }

        public bool TryStartNext()
        {
            if (Current != null || !isActiveAndEnabled)
                return false;
            for (int offset = 0; offset < _skills.Length; offset++)
            {
                int index = (_nextIndex + offset) % _skills.Length;
                BossSkill skill = _skills[index];
                if (!IsReady(skill))
                    continue;
                Current = skill;
                Recovery = skill.Recovery;
                _nextIndex = (index + 1) % _skills.Length;
                if (!skill.Begin(_owner))
                {
                    Current = null;
                    return false;
                }
                if (Current == skill && skill.IsRunning)
                    SkillStarted?.Invoke(skill);
                return IsRunning;
            }
            return false;
        }

        public void TickCurrent(float deltaTime)
        {
            BossSkill skill = Current;
            if (skill == null)
                return;
            skill.Tick(deltaTime);
            if (Current == skill && !skill.IsRunning)
            {
                Current = null;
                SkillFinished?.Invoke(skill);
            }
            else if (Current == skill && _backgroundBarrage == null &&
                skill is BossWordBarrageSkill barrage && barrage.CanContinueInBackground)
            {
                barrage.ContinueInBackground();
                _backgroundBarrage = barrage;
                Current = null;
                Recovery = barrage.ConcurrentSkillDelay;
            }
        }

        public void TickBackground(float deltaTime)
        {
            BossWordBarrageSkill barrage = _backgroundBarrage;
            if (barrage == null)
                return;
            barrage.Tick(deltaTime);
            if (_backgroundBarrage == barrage && !barrage.IsRunning)
            {
                _backgroundBarrage = null;
                SkillFinished?.Invoke(barrage);
            }
        }

        public void TickCooldowns(float deltaTime)
        {
            foreach (BossSkill skill in _skills)
                if (skill != null)
                    skill.TickCooldown(deltaTime);
        }

        public void ResetCooldowns()
        {
            _nextIndex = 0;
            foreach (BossSkill skill in _skills)
                if (skill != null)
                    skill.ResetCooldown();
        }

        public void CancelCurrent()
        {
            BossSkill skill = Current;
            Current = null;
            if (skill != null)
                skill.Cancel();
        }

        private void OnDisable()
        {
            CancelAll();
        }

        public void CancelAll()
        {
            BossWordBarrageSkill barrage = _backgroundBarrage;
            _backgroundBarrage = null;
            CancelCurrent();
            barrage?.Cancel();
        }
    }
}
