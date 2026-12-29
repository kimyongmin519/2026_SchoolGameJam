using System;
using GGMLib.ModuleSystems;
using UnityEngine;
using UnityEngine.Events;

namespace GDH
{
    [DisallowMultipleComponent]
    public class HealthModule : MonoBehaviour, IModule, IDamagable
    {
        [Tooltip("적은 EnemyDataSO의 체력으로 덮어쓴다.")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float _hitInvulnerabilityDuration;
        private float _invulnerableUntil;

        public float InvulnerabilityRemaining => Mathf.Max(0f, _invulnerableUntil - Time.time);
        public bool IsInvulnerable => InvulnerabilityRemaining > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, Vector2> OnDamaged;
        public UnityEvent OnDamagedEvent;
        public event Action OnDeath;
        public float MaxHealth => maxHealth;
        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }
        private void Awake()
        {
            ResetHealth(maxHealth);
        }
        public void Initialize(ModuleOwner owner) { }
        public void GrantInvulnerabilityUntilReset() => _invulnerableUntil = float.PositiveInfinity;
        public void ResetHealth(float newMaxHealth)
        {
            maxHealth = Mathf.Max(1f, newMaxHealth);
            CurrentHealth = maxHealth;
            IsDead = false;
            _invulnerableUntil = 0f;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
        public void TakeDamage(float damage, Vector2 knockback = default)
        {
            if (IsDead || IsInvulnerable || damage <= 0f) return;

            // Arm before callbacks so additional hits in the same frame are also rejected.
            _invulnerableUntil = Time.time + Mathf.Max(0f, _hitInvulnerabilityDuration);

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            IsDead = CurrentHealth <= 0f;

            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(damage, knockback);
            OnDamagedEvent?.Invoke();

            if (IsDead) OnDeath?.Invoke();
        }
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
