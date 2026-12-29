using GGMLib.EventSystem;

namespace KYM.CombatSystem
{
    public sealed class TextWeaponRequestedEvent : GameEvent
    {
        public TextWeaponModule Weapon { get; }
        public string Text { get; }

        public TextWeaponRequestedEvent(TextWeaponModule weapon, string text)
        {
            Weapon = weapon;
            Text = text;
        }
    }

    public sealed class TextWeaponChangedEvent : GameEvent
    {
        public TextWeaponModule Weapon { get; }
        public string Previous { get; }
        public string Current { get; }

        public TextWeaponChangedEvent(TextWeaponModule weapon, string previous, string current)
        {
            Weapon = weapon;
            Previous = previous;
            Current = current;
        }
    }
}
