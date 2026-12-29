using UnityEngine;

namespace KYM.CombatSystem
{
    // Run data lives outside scene objects and is never written to disk.
    public static class WordWeaponSession
    {
        public static WordWeaponInventory Inventory { get; } = new WordWeaponInventory();
        public static int Revision { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void InitializeSession()
        {
            ResetInventory();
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
