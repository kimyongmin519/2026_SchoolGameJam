using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public sealed class WordInventoryReceiver : MonoBehaviour
    {
        public void AcquireWord(string text)
        {
            WordWeaponSession.Inventory.Acquire(text);
        }

        // Matches WordBoard.WordSelected's dynamic (string, float) event.
        public void AcquireSelectedWord(string text, float power)
        {
            WordWeaponSession.Inventory.Acquire(text, Mathf.Max(0f, power));
        }

        public void GameOver()
        {
            WordWeaponSession.GameOver();
        }

        public void GameClear()
        {
            WordWeaponSession.GameClear();
        }
    }
}
