using System.Collections;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using KYM.Enemies.Bosses;
using UnityEngine;
using Boss = Member.Member.KYM.Scripts.Enemies.Boss.Boss;
using BossStateType = KYM.Enemies.Bosses.BossStateType;

namespace KYR
{
    [DisallowMultipleComponent]
    public sealed class SpikeBossSound : MonoBehaviour
    {
        private const float PauseStopTime = 0.3f;

        [SerializeField] private GameEventChannelSO _soundChannel;

        [Header("사운드")]
        [SerializeField] private SoundClipSO _wallHit;
        [SerializeField] private SoundClipSO _phaseTwo;
        [SerializeField] private SoundClipSO _spikeFire;
        [SerializeField] private SoundClipSO _chargeWindup;
        [SerializeField] private SoundClipSO _chargeDash;
        [SerializeField] private SoundClipSO _chargeImpact;
        [SerializeField] private SoundClipSO _stun;
        [SerializeField, Min(0f)] private float _stunDelay = 0.4f;

        private Boss _boss;
        private Coroutine _stunLoop;
        private bool _chargeSoundPlaying;
        private float _pausedTime;
        private BossReflectMovement _movement;
        private BossPhaseModule _phases;
        private BossSpikeBurstSkill _spikes;
        private BossPlayerChargeSkill _charge;

        private void Awake()
        {
            _boss = GetComponent<Boss>();
            _movement = GetComponentInChildren<BossReflectMovement>(true);
            _phases = GetComponentInChildren<BossPhaseModule>(true);
            _spikes = GetComponentInChildren<BossSpikeBurstSkill>(true);
            _charge = GetComponentInChildren<BossPlayerChargeSkill>(true);
        }

        private void OnEnable()
        {
            if (_boss != null) _boss.StateChanged += HandleStateChanged;
            if (_movement != null) _movement.Reflected += HandleReflected;
            if (_phases != null) _phases.PhaseChanged += HandlePhaseChanged;
            if (_spikes != null) _spikes.BurstFired += HandleBurstFired;
            if (_charge != null) _charge.WindupStarted += HandleWindupStarted;
            if (_charge != null) _charge.ChargeStarted += HandleChargeStarted;
            if (_charge != null) _charge.ChargeEnded += StopChargeSound;
            if (_charge != null) _charge.WallImpacted += HandleWallImpacted;
        }

        private void OnDisable()
        {
            StopStunLoop();
            StopChargeSound();
            if (_boss != null) _boss.StateChanged -= HandleStateChanged;
            if (_movement != null) _movement.Reflected -= HandleReflected;
            if (_phases != null) _phases.PhaseChanged -= HandlePhaseChanged;
            if (_spikes != null) _spikes.BurstFired -= HandleBurstFired;
            if (_charge != null) _charge.WindupStarted -= HandleWindupStarted;
            if (_charge != null) _charge.ChargeStarted -= HandleChargeStarted;
            if (_charge != null) _charge.ChargeEnded -= StopChargeSound;
            if (_charge != null) _charge.WallImpacted -= HandleWallImpacted;
        }

        private void Update()
        {
            _pausedTime = Time.timeScale > 0f ? 0f : _pausedTime + Time.unscaledDeltaTime;
            if (_pausedTime >= PauseStopTime) StopChargeSound();
        }

        private void HandleStateChanged(BossStateType state)
        {
            StopStunLoop();
            if (state == BossStateType.Stun && _stun != null && _stun.audioClip != null)
                _stunLoop = StartCoroutine(StunLoop());
        }

        private IEnumerator StunLoop()
        {
            float length = Mathf.Max(0.1f, _stun.audioClip.length / _stun.pitch);
            yield return new WaitForSeconds(_stunDelay);
            while (_boss.StunRemaining >= length * 0.5f)
            {
                Request(_stun);
                yield return new WaitForSeconds(length);
            }
            _stunLoop = null;
        }

        private void StopStunLoop()
        {
            if (_stunLoop == null) return;
            StopCoroutine(_stunLoop);
            _stunLoop = null;
        }

        private void HandleReflected(Vector2 direction) => Request(_wallHit);

        private void HandlePhaseChanged(int phase)
        {
            if (phase == 2) Request(_phaseTwo);
        }

        private void HandleBurstFired() => Request(_spikeFire);

        private void HandleWindupStarted() => PlayChargeSound(_chargeWindup);

        private void HandleChargeStarted() => PlayChargeSound(_chargeDash);

        private void PlayChargeSound(SoundClipSO clip)
        {
            StopChargeSound();
            if (_soundChannel == null || clip == null) return;
            Request(clip);
            _chargeSoundPlaying = clip.loop;
        }

        private void StopChargeSound()
        {
            if (!_chargeSoundPlaying) return;
            _chargeSoundPlaying = false;
            _soundChannel.RaiseEvent(SoundEvent.StopSoundEvent.Init());
        }

        private void HandleWallImpacted() => Request(_chargeImpact);

        private void Request(SoundClipSO clip)
        {
            if (_soundChannel == null || clip == null) return;
            _soundChannel.RaiseEvent(SoundEvent.PlaySoundEvent.Init(transform.position, clip));
        }
    }
}
