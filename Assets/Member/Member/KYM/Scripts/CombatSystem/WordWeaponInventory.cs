using System;
using System.Collections.Generic;

namespace KYM.CombatSystem
{
    // Entries retain acquisition order even when a newer word is equipped.
    public sealed class WordWeaponInventory
    {
        private readonly List<string> _words = new List<string>();
        private readonly List<float?> _powers = new List<float?>();
        private readonly IReadOnlyList<string> _view;
        private int _equippedIndex = -1;

        public WordWeaponInventory()
        {
            _view = _words.AsReadOnly();
        }

        public IReadOnlyList<string> Words => _view;
        public string Current => _equippedIndex >= 0 ? _words[_equippedIndex] : string.Empty;
        public float? CurrentPower => _equippedIndex >= 0 ? _powers[_equippedIndex] : null;
        public event Action Changed;

        public void Acquire(string text) => Acquire(text, null);

        internal void Acquire(string text, float? power)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            text = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
            _words.Add(text);
            _powers.Add(power);
            _equippedIndex = _words.Count - 1;
            Changed?.Invoke();
        }

        public bool TryRemoveCurrent(out string text)
        {
            text = Current;
            if (_equippedIndex < 0)
                return false;
            _words.RemoveAt(_equippedIndex);
            _powers.RemoveAt(_equippedIndex);
            _equippedIndex = _words.Count > 0 ? 0 : -1;
            Changed?.Invoke();
            return true;
        }

        internal void CopyFrom(WordWeaponInventory source)
        {
            _words.Clear();
            _words.AddRange(source._words);
            _powers.Clear();
            _powers.AddRange(source._powers);
            _equippedIndex = source._equippedIndex;
            Changed?.Invoke();
        }

        public void Clear()
        {
            _words.Clear();
            _powers.Clear();
            _equippedIndex = -1;
            Changed?.Invoke();
        }
    }
}
