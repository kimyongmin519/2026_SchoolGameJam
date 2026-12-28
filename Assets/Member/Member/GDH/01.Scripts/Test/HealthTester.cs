using UnityEngine;

namespace GDH
{
    public class HealthTester : MonoBehaviour
    {
        [SerializeField] private HealthModule health;

        private void Update()
        {
            if (health.IsDead)
                Destroy(gameObject);
        }
    }
}
