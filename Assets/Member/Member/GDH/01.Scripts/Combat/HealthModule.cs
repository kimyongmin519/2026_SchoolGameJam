using System;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace GDH
{
    /// <summary>적과 플레이어가 함께 쓸 수 있는 체력 컴포넌트.</summary>
    [DisallowMultipleComponent]
    public class HealthModule : MonoBehaviour, IModule, IDamagable
    {
        [Tooltip("적은 EnemyDataSO의 체력으로 덮어쓴다.")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        /// <summary>(현재 체력, 최대 체력) - 체력바 갱신용</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>(받은 피해, 넉백) - 죽는 타격에도 호출된다.</summary>
        public event Action<float, Vector2> Damaged;

        public event Action Died;

        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }

        private void Awake()
        {
            ResetHealth(maxHealth);
        }

        // ModuleOwner 없이도 쓸 수 있게 Awake에서 스스로 초기화하므로 여기서는 할 일이 없다.
        public void Initialize(ModuleOwner owner) { }

        /// <summary>최대 체력을 설정하고 완전히 회복시킨다. 부활이나 풀 재사용에도 쓴다.</summary>
        public void ResetHealth(float newMaxHealth)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            CurrentHealth = maxHealth;
            IsDead = false;
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void TakeDamage(float damage, Vector2 knockback = default)
        {
            if (IsDead || damage <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            IsDead = CurrentHealth <= 0f;

            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            Damaged?.Invoke(damage, knockback);

            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
