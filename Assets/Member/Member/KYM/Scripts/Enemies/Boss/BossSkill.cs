using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    /// <summary>Skills are components, not IModules: multiple skills of the same type are allowed.</summary>
    public abstract class BossSkill : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _minimumRange;
        [SerializeField, Min(0f)] private float _maximumRange = 2f;
        [SerializeField, Min(0f)] private float _windup = 0.4f;
        [SerializeField, Min(0f)] private float _duration = 0.2f;
        [SerializeField, Min(0f)] private float _cooldown = 3f;
        [SerializeField, Min(0f)] private float _recovery = 0.5f;

        private float _elapsed;
        private bool _executed;
        private float _activeElapsed;

        protected Boss Owner { get; private set; }
        public bool IsRunning { get; private set; }
        public float CooldownRemaining { get; private set; }
        public float Recovery => _recovery;

        public bool CanUse(Boss boss)
        {
            return isActiveAndEnabled && !IsRunning && CooldownRemaining <= 0f &&
                boss != null && boss.isActiveAndEnabled && boss.Health != null && !boss.Health.IsDead && boss.HasTarget &&
                IsTargetInRange(boss) &&
                CanExecute(boss);
        }

        protected virtual bool CanExecute(Boss boss) => true;
        protected virtual bool IsTargetInRange(Boss boss) =>
            boss.TargetDistance >= _minimumRange && boss.TargetDistance <= _maximumRange;
        protected virtual float InitialCooldown => 0f;
        protected virtual bool ShouldTickCooldown => true;
        protected virtual float ActiveDuration => _duration;
        protected virtual float WindupDuration => _windup;
        protected virtual bool RequiresTargetDuringExecution => true;
        protected virtual bool IsExecutionReady => true;

        internal void Initialize(Boss boss)
        {
            Owner = boss;
            ResetCooldown();
        }

        internal bool Begin(Boss boss)
        {
            if (!CanUse(boss))
                return false;
            Owner = boss;
            _elapsed = 0f;
            _executed = false;
            _activeElapsed = 0f;
            CooldownRemaining = _cooldown;
            IsRunning = true;
            OnStarted();
            return true;
        }

        internal void Tick(float deltaTime)
        {
            if (!IsRunning)
                return;
            if (!isActiveAndEnabled || Owner == null || !Owner.isActiveAndEnabled ||
                Owner.Health.IsDead || ((!_executed || RequiresTargetDuringExecution) && !Owner.HasTarget))
            {
                Cancel();
                return;
            }
            float previous = _elapsed;
            float windup = Mathf.Max(0f, WindupDuration);
            _elapsed += Mathf.Max(0f, deltaTime);
            if (!_executed)
                OnWindupTick(Mathf.Min(_elapsed, windup));
            if (!IsRunning)
                return;
            if (!_executed && _elapsed >= windup && IsExecutionReady)
            {
                _executed = true;
                OnExecute();
            }
            if (!IsRunning)
                return;
            if (_executed)
            {
                float activeDelta = Mathf.Max(0f, Mathf.Min(
                    _elapsed - Mathf.Max(previous, windup), ActiveDuration - _activeElapsed));
                _activeElapsed += activeDelta;
                OnActiveTick(activeDelta);
            }
            if (IsRunning && _executed && _activeElapsed >= ActiveDuration)
                Finish(false);
        }

        internal void TickCooldown(float deltaTime)
        {
            if (ShouldTickCooldown)
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Mathf.Max(0f, deltaTime));
        }

        internal void ResetCooldown() => CooldownRemaining = Mathf.Max(0f, InitialCooldown);
        public void Cancel()
        {
            if (IsRunning)
                Finish(true);
        }

        protected void Complete()
        {
            if (IsRunning)
                Finish(false);
        }

        private void Finish(bool cancelled)
        {
            IsRunning = false;
            OnStopped(cancelled);
        }

        protected virtual void OnStarted() { }
        protected virtual void OnWindupTick(float elapsed) { }
        protected abstract void OnExecute();
        protected virtual void OnActiveTick(float deltaTime) { }
        protected virtual void OnStopped(bool cancelled) { }

        protected virtual void OnDisable()
        {
            Cancel();
        }
    }
}
