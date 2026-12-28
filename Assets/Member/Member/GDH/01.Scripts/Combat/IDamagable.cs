using UnityEngine;

namespace GDH
{
    public interface IDamagable
    {
        bool IsDead { get; }
        void TakeDamage(float damage, Vector2 knockback = default);
    }
}
