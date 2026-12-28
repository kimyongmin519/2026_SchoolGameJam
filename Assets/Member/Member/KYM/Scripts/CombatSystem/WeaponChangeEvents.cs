using GGMLib.EventSystem;

namespace KYM.CombatSystem
{
    public sealed class WeaponChangeRequestedEvent : GameEvent
    {
        public Weapon Weapon { get; }
        public WeaponDataSO Data { get; }

        public WeaponChangeRequestedEvent(Weapon weapon, WeaponDataSO data)
        {
            Weapon = weapon;
            Data = data;
        }
    }

    public sealed class WeaponChangedEvent : GameEvent
    {
        public Weapon Weapon { get; }
        public WeaponDataSO Previous { get; }
        public WeaponDataSO Current { get; }

        public WeaponChangedEvent(Weapon weapon, WeaponDataSO previous, WeaponDataSO current)
        {
            Weapon = weapon;
            Previous = previous;
            Current = current;
        }
    }
}
