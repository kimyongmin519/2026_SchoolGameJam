using UnityEngine;
using UnityEngine.InputSystem;

namespace GDH
{
    public class HealthTester : MonoBehaviour
    {
        [SerializeField] private HealthModule health;

        private void Awake()
        {
            health.OnDamaged += DamageDebug;
            health.OnDeath += HandleDeath;
        }
        private void Update()
        {
            if(Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                DamageAgent();
            }
        }
        private void OnDestroy()
        {
            health.OnDamaged -= DamageDebug;
            health.OnDeath -= HandleDeath;
        }
        [ContextMenu("DamageTest")]
        private void DamageAgent()
        {
            health.TakeDamage(1);
        }

        private void DamageDebug(float dmg, Vector2 kb)
        {
            Debug.Log($"TookDamage {dmg}");
        }
        private void HandleDeath()
        {
            Destroy(gameObject);
        }
    }
}
