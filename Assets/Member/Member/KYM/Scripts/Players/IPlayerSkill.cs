using System;

namespace KYM.Players
{
    /// <summary>UI can query a skill immediately, then subscribe for state and cooldown updates.</summary>
    public interface IPlayerSkill
    {
        bool CanUse { get; }
        bool IsActive { get; }
        float CooldownDuration { get; }
        float CooldownRemaining { get; }
        /// <summary>0 when ready, 1 when the full cooldown remains.</summary>
        float CooldownNormalized { get; }
        event Action StateChanged;
        bool TryUse();
        void Cancel();
    }
}
