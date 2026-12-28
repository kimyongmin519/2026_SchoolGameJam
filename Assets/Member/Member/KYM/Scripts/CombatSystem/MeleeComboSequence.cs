using System;

namespace KYM.CombatSystem
{
    // Input sequencing is independent of animation playback and Unity frame timing.
    internal sealed class MeleeComboSequence
    {
        private int _count;
        private int _nextStep;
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

        // Every attack needs a fresh input while idle; active attacks never buffer another input.
        public bool TryRequest(double now, out int step)
        {
            step = -1;
            if (_count == 0 || IsAttacking)
                return false;

            if (now > _deadline)
                _nextStep = 0;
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
            _deadline = double.NegativeInfinity;
        }

        private int BeginAttack()
        {
            CurrentStep = _nextStep;
            return CurrentStep;
        }
    }
}
