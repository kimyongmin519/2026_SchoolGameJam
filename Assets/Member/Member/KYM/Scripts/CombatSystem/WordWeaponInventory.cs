using System.Collections.Generic;

namespace KYM.CombatSystem
{
    // Entries retain acquisition order even when a newer word is equipped.
    public sealed class WordWeaponInventory
    {
        private readonly List<string> _words = new List<string>();
        private readonly IReadOnlyList<string> _view;
        private int _equippedIndex = -1;

        public WordWeaponInventory()
        {
            _view = _words.AsReadOnly();
        }

        public IReadOnlyList<string> Words => _view;
        public string Current => _equippedIndex >= 0 ? _words[_equippedIndex] : string.Empty;

        public void Acquire(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            _words.Add(text);
            _equippedIndex = _words.Count - 1;
        }

        public bool TryRemoveCurrent(out string text)
        {
            text = Current;
            if (_equippedIndex < 0)
                return false;
            _words.RemoveAt(_equippedIndex);
            _equippedIndex = _words.Count > 0 ? 0 : -1;
            return true;
        }

        public void Clear()
        {
            _words.Clear();
            _equippedIndex = -1;
        }
    }
}
