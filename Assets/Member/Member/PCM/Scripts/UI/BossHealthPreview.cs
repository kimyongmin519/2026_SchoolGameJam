using GDH;
using UnityEngine;

namespace PCM.UI
{
    [DisallowMultipleComponent]
    public sealed class BossHealthPreview : MonoBehaviour
    {
        [SerializeField] private HealthModule health;

        [ContextMenu("Boss HUD Test/Damage 50")]
        private void Damage()
        {
            if (Application.isPlaying && health) health.TakeDamage(50f);
        }

        [ContextMenu("Boss HUD Test/Heal 50")]
        private void Heal()
        {
            if (Application.isPlaying && health) health.Heal(50f);
        }

        [ContextMenu("Boss HUD Test/Reset Health")]
        private void ResetHealth()
        {
            if (Application.isPlaying && health) health.ResetHealth(health.MaxHealth);
        }
    }
}
