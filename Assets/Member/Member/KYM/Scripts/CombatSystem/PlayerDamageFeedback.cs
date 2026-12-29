using System;
using GDH;
using KYM.Players;
using UnityEngine;
using UnityEngine.SceneManagement;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.CombatSystem
{
    internal static class PlayerDamageFeedback
    {
        internal static event Action<Scene, Vector3, Vector2, float> Applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Applied = null;

        internal static void Apply(IDamagable target, Transform attacker, float damage,
            Vector2 knockback, Vector3 hitPoint, Vector2 hitNormal)
        {
            if (target == null) return;

            var publish = Applied;
            if (publish == null || !attacker || !attacker.GetComponentInParent<PlayerController>() ||
                target is not Component victim || !victim || victim.GetComponentInParent<PlayerController>())
            {
                target.TakeDamage(damage, knockback);
                return;
            }

            HealthModule health = target switch
            {
                BossActor boss => boss.Health,
                AbstractEnemy enemy => enemy.Health,
                HealthModule module => module,
                _ => null
            };

            if (!health)
            {
                target.TakeDamage(damage, knockback);
                return;
            }

            Scene scene = victim.gameObject.scene;
            float previous = health.CurrentHealth;
            target.TakeDamage(damage, knockback);
            float applied = previous - health.CurrentHealth;
            if (applied > 0f)
                publish(scene, hitPoint, hitNormal, applied);
        }
    }
}
