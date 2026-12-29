using UnityEngine;

namespace KYM.CombatSystem
{
    // Run data lives outside scene objects and is never written to disk.
    public static class WordWeaponSession
    {
        private static bool _testWordChecked;
        public static WordWeaponInventory Inventory { get; } = new WordWeaponInventory();
        public static int Revision { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeSession()
        {
            _testWordChecked = false;
            ResetInventory();
        }

        public static void GrantTestWordIfEmpty(string text)
        {
            if (_testWordChecked || string.IsNullOrWhiteSpace(text))
                return;
            _testWordChecked = true;
            if (Inventory.Words.Count == 0)
                Inventory.Acquire(text);
        }

        public static void GameOver()
        {
            ResetInventory();
        }

        public static void GameClear()
        {
            ResetInventory();
        }

        private static void ResetInventory()
        {
            // Invalidate words still in flight so they cannot refill an ended run.
            Revision++;
            Inventory.Clear();
        }
    }
}
