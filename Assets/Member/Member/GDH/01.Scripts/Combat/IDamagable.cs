using UnityEngine;

namespace GDH
{
    /// <summary>체력 피해를 받을 수 있는 모든 대상(적, 플레이어, 상자 등)이 구현한다.</summary>
    public interface IDamagable
    {
        bool IsDead { get; }

        /// <param name="damage">깎을 체력</param>
        /// <param name="knockback">밀려날 방향 * 속도. 넉백이 없으면 생략한다.</param>
        void TakeDamage(float damage, Vector2 knockback = default);
    }
}
