using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using KYM.Enemies.Bosses;
using Member.Member.KYM.Scripts.Agents;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.AudioSystem
{
    [DisallowMultipleComponent]
    public sealed class NerdBossSound : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _soundChannel;

        [Header("바운싱 투사체 발사")]
        [SerializeField] private SoundClipSO _bouncingShot;
        [Header("WordBarrage")]
        [SerializeField] private SoundClipSO _wordBarrageStarted;
        [Tooltip("WordBarrage 애니메이션에서 SoundEventTrigger(0)으로 재생합니다.")]
        [SerializeField] private SoundClipSO _wordBarrageEvent;
        [Header("AreaSweep")]
        [SerializeField] private SoundClipSO _areaSweepStarted;
        [Tooltip("AreaSweep 애니메이션에서 SoundEventTrigger(0)으로 재생합니다.")]
        [SerializeField] private SoundClipSO _areaSweepFirstEvent;
        [Tooltip("AreaSweep 애니메이션에서 SoundEventTrigger(1)로 재생합니다.")]
        [SerializeField] private SoundClipSO _areaSweepSecondEvent;
        [Header("Phase Two Clap 시작")]
        [SerializeField] private SoundClipSO _clapStarted;

        private BossSkillModule _skills;
        private BossBouncingShotSkill _bouncing;
        private AgentTrigger _trigger;

        private void Awake()
        {
            _skills = GetComponentInChildren<BossSkillModule>(true);
            _bouncing = GetComponentInChildren<BossBouncingShotSkill>(true);
            BossRenderer renderer = GetComponentInChildren<BossRenderer>(true);
            if (renderer != null)
                _trigger = renderer.GetComponent<AgentTrigger>();
        }

        private void OnEnable()
        {
            if (_skills != null)
                _skills.SkillStarted += HandleSkillStarted;
            if (_bouncing != null)
                _bouncing.ProjectileFired += HandleProjectileFired;
            if (_trigger != null)
                _trigger.OnSoundEvent += HandleSoundEvent;
        }

        private void OnDisable()
        {
            if (_skills != null)
                _skills.SkillStarted -= HandleSkillStarted;
            if (_bouncing != null)
                _bouncing.ProjectileFired -= HandleProjectileFired;
            if (_trigger != null)
                _trigger.OnSoundEvent -= HandleSoundEvent;
        }

        private void HandleProjectileFired() => Play(_bouncingShot);

        private void HandleSkillStarted(BossSkill skill)
        {
            switch (skill)
            {
                case BossWordBarrageSkill:
                    Play(_wordBarrageStarted);
                    break;
                case BossHalfArenaSweepSkill:
                    Play(_areaSweepStarted);
                    break;
                case BossClapSkill:
                    Play(_clapStarted);
                    break;
            }
        }

        private void HandleSoundEvent(int soundIndex)
        {
            if (_skills == null || !_skills.IsRunning)
                return;

            switch (_skills.Current)
            {
                case BossWordBarrageSkill when soundIndex == 0:
                    Play(_wordBarrageEvent);
                    break;
                case BossHalfArenaSweepSkill when soundIndex == 0:
                    Play(_areaSweepFirstEvent);
                    break;
                case BossHalfArenaSweepSkill when soundIndex == 1:
                    Play(_areaSweepSecondEvent);
                    break;
            }
        }

        private void Play(SoundClipSO clip)
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f || _soundChannel == null || clip == null)
                return;

            _soundChannel.RaiseEvent(new PlaySoundEvent().Init(transform.position, clip));
        }
    }
}
