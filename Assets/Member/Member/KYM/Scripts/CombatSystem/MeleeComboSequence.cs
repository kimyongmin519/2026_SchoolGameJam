using System;

namespace KYM.CombatSystem
{
    // Input sequencing is independent of animation playback and Unity frame timing.
    internal sealed class MeleeComboSequence
    {
        private int _count;
        private int _nextStep;
        private bool _queued;
        private double _deadline = double.NegativeInfinity;

        public int CurrentStep { get; private set; } = -1;
        public bool IsAttacking => CurrentStep >= 0;

        public void Configure(int count)
        {
            count = Math.Max(0, count);
            if (_count == count)
                return;
            _count = count;
            Reset();
        }

        // A negative step means the request was buffered behind the active attack.
        public bool TryRequest(double now, out int step)
        {
            step = -1;
            if (_count == 0)
                return false;
            if (IsAttacking)
            {
                _queued = true;
                return true;
            }

            if (!_queued && now > _deadline)
                _nextStep = 0;
            step = BeginAttack();
            return true;
        }

        public bool TryConsumeBuffered(out int step)
        {
            step = -1;
            if (IsAttacking || !_queued || _count == 0)
                return false;
            step = BeginAttack();
            return true;
        }

        public void Complete(bool completed, double now, double resetDelay)
        {
            if (!IsAttacking)
                return;
            if (!completed)
            {
                Reset();
                return;
            }

            _nextStep = (CurrentStep + 1) % _count;
            CurrentStep = -1;
            _deadline = now + Math.Max(0d, resetDelay);
        }

        public void Reset()
        {
            CurrentStep = -1;
            _nextStep = 0;
            _queued = false;
            _deadline = double.NegativeInfinity;
        }

        private int BeginAttack()
        {
            _queued = false;
            CurrentStep = _nextStep;
            return CurrentStep;
        }
    }
}
