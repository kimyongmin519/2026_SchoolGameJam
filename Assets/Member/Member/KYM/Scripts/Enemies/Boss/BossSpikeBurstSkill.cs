using System;
using KYM.CombatSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossSpikeBurstSkill : BossSkill
    {
        public const int SpikeCount = 12;

        [SerializeField] private Projectile _spikePrefab;
        [SerializeField, Min(0.02f)] private float _minimumFlightTime = 2f;
        [SerializeField, Min(0.02f)] private float _maximumFlightTime = 5f;
        [SerializeField] private float _angleOffset;
        [Header("공격 예고")]
        [SerializeField, Min(0.01f)] private float _rangeLength = 10f;
        [SerializeField, Min(0.01f)] private float _rangeWidth = 0.25f;
        [Header("애니메이션")]
        [SerializeField] private string _animationState = "Base Layer.SpikeBurst";
        [SerializeField] private BossScaleMotionSettings _punch = BossScaleMotionSettings.Punch;
        [Header("2페이즈 연속 발사")]
        [SerializeField, Min(0.01f)] private float _secondBurstDelay = 0.3f;
        [SerializeField] private float _secondBurstAngle = 15f;

        private readonly Vector2[] _rangeTargets = new Vector2[SpikeCount];
        private AttackRangeIndicatorModule _indicator;
        private BossRenderer _renderer;
        private float _shotAngleOffset;
        private bool _doubleBurst;
        private int _shotsFired;
        private float _burstElapsed;

        public event Action BurstFired;
        public Projectile SpikePrefab => _spikePrefab;

        protected override float InitialCooldown => UnityEngine.Random.Range(
            Mathf.Max(0.02f, _minimumFlightTime), Mathf.Max(_minimumFlightTime, _maximumFlightTime, 0.02f));
        protected override bool ShouldTickCooldown => !IsRunning && isActiveAndEnabled &&
            Owner != null && Owner.CurrentState == BossStateType.Move;
        protected override bool IsTargetInRange(Boss boss) => true;
        protected override bool CanExecute(Boss boss) => _spikePrefab != null;
        protected override float ActiveDuration => base.ActiveDuration + (_doubleBurst ? _secondBurstDelay : 0f);

        protected override void OnStarted()
        {
            _renderer = Owner.GetModule<BossRenderer>();
            _renderer?.Play(_animationState);
            _shotAngleOffset = _angleOffset;
            _doubleBurst = Owner.Phases != null && Owner.Phases.CurrentPhase >= 2;
            _shotsFired = 0;
            _burstElapsed = 0f;
            _indicator = Owner.GetModule<AttackRangeIndicatorModule>();
            ShowRange();
        }

        private void ShowRange()
        {
            if (_indicator == null || _spikePrefab == null)
                return;
            for (int i = 0; i < SpikeCount; i++)
                _rangeTargets[i] = _indicator.ClipToWall(Owner.Body.position, GetDirection(i), _rangeLength, _spikePrefab.WallLayers);
            _indicator.Show(Owner.Body.position, _rangeTargets, _rangeWidth);
        }

        private Vector2 GetDirection(int index)
        {
            float angle = (_shotAngleOffset + index * (360f / SpikeCount)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        protected override void OnExecute()
        {
            Fire();
            if (IsRunning && _doubleBurst)
            {
                _shotAngleOffset = _angleOffset + _secondBurstAngle;
                ShowRange();
            }
        }

        protected override void OnActiveTick(float deltaTime)
        {
            _burstElapsed += deltaTime;
            if (_doubleBurst && _shotsFired == 1 && _burstElapsed >= _secondBurstDelay)
                Fire();
        }

        private void Fire()
        {
            _indicator?.Hide();
            if (_spikePrefab == null)
                return;
            if (_shotsFired > 0)
                _renderer?.Play(_animationState);
            for (int i = 0; i < SpikeCount; i++)
            {
                Vector2 direction = GetDirection(i);
                Projectile spike = Instantiate(_spikePrefab, Owner.Body.position, Quaternion.identity);
                spike.gameObject.SetActive(true);
                spike.Launch(Owner.transform, direction);
            }
            _shotsFired++;
            _renderer?.Punch(_punch);
            BurstFired?.Invoke();
        }

        protected override void OnStopped(bool cancelled)
        {
            _indicator?.Hide();
            if (cancelled)
                _renderer?.Stop();
            // Select a new flight interval after the pause; cooldown only advances while moving.
            ResetCooldown();
        }
    }
}
