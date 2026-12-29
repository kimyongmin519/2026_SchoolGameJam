using System;
using KYM.CombatSystem;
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

        public event Action BurstFired;
        public Projectile SpikePrefab => _spikePrefab;

        protected override float InitialCooldown => UnityEngine.Random.Range(
            Mathf.Max(0.02f, _minimumFlightTime), Mathf.Max(_minimumFlightTime, _maximumFlightTime, 0.02f));
        protected override bool ShouldTickCooldown => !IsRunning && isActiveAndEnabled &&
            Owner != null && Owner.CurrentState == BossStateType.Move;
        protected override bool IsTargetInRange(Boss boss) => true;
        protected override bool CanExecute(Boss boss) => _spikePrefab != null;

        protected override void OnExecute()
        {
            if (_spikePrefab == null)
                return;
            for (int i = 0; i < SpikeCount; i++)
            {
                float angle = (_angleOffset + i * (360f / SpikeCount)) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Projectile spike = Instantiate(_spikePrefab, Owner.Body.position, Quaternion.identity);
                spike.gameObject.SetActive(true);
                spike.Launch(Owner.transform, direction);
            }
            BurstFired?.Invoke();
        }

        protected override void OnStopped(bool cancelled)
        {
            // Select a new flight interval after the pause; cooldown only advances while moving.
            ResetCooldown();
        }
    }
}
