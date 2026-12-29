using System;

namespace KYM.CombatSystem
{
    // Input sequencing is independent of animation playback and Unity frame timing.
    internal sealed class MeleeComboSequence
    {
        private int _count;

        public int CurrentStep { get; private set; } = -1;
        public bool IsAttacking => CurrentStep >= 0;
        public bool IsComboWindowOpen { get; private set; }

        public void Configure(int count)
        {
            count = Math.Max(0, count);
            if (_count == count)
                return;
            _count = count;
            Reset();
        }

        // Only a fresh input inside the recovery window can interrupt an active attack.
        public bool TryRequest(out int step)
        {
            step = -1;
            if (_count == 0 || IsAttacking && !IsComboWindowOpen)
                return false;

            CurrentStep = IsAttacking ? (CurrentStep + 1) % _count : 0;
            IsComboWindowOpen = false;
            step = CurrentStep;
            return true;
        }

        public void OpenComboWindow()
        {
            if (IsAttacking)
                IsComboWindowOpen = true;
        }

        public void Reset()
        {
            CurrentStep = -1;
            IsComboWindowOpen = false;
        }

        public void RestoreComboWindow(int step)
        {
            if (step < 0 || step >= _count)
                return;
            CurrentStep = step;
            IsComboWindowOpen = true;
        }
    }
}
