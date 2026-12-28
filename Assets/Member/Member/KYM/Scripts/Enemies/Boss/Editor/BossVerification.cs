using System;
using System.Reflection;
using GDH;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KYM.Enemies.Bosses.Editor
{
    public static class BossVerification
    {
        private static int _checks;

        [MenuItem("Tools/KYM/Verify Boss")]
        public static void Run()
        {
            Scene previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
            {
                if (!Application.isBatchMode)
                {
                    Debug.LogWarning("Save the untitled scene before running Boss verification.");
                    return;
                }
                // A fresh batch project starts with an untitled scene, which blocks additive scenes.
                EditorSceneManager.SaveScene(previous, "Assets/BossVerificationBaseline.unity");
            }
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Boss boss = null;
            _checks = 0;
            try
            {
                SceneManager.SetActiveScene(fixture);
                var root = new GameObject("Boss verification");
                var modules = new GameObject("Modules");
                modules.transform.SetParent(root.transform);
                var health = modules.AddComponent<HealthModule>();
                health.ResetHealth(100f);
                var movement = modules.AddComponent<BossChaseMovement>();
                var skills = modules.AddComponent<BossSkillModule>();
                var skillObject = new GameObject("Skills");
                skillObject.transform.SetParent(root.transform);
                var first = skillObject.AddComponent<BossAreaAttackSkill>();
                var second = skillObject.AddComponent<BossAreaAttackSkill>();
                Set(first, "_windup", 0.1f);
                Set(first, "_duration", 0.1f);
                Set(second, "_windup", 0.1f);
                Set(second, "_duration", 0.1f);
                boss = root.AddComponent<Boss>();
                Set(boss, "_findPlayerAutomatically", false);
                Invoke(boss, "Awake");
                Invoke(boss, "OnEnable");
                var machine = (BossStateMachine)Get(boss, "_stateMachine");

                var target = new GameObject("Target", typeof(CircleCollider2D), typeof(HealthModule));
                target.AddComponent<CircleCollider2D>();
                HealthModule targetHealth = target.GetComponent<HealthModule>();
                targetHealth.ResetHealth(1000f);
                target.transform.position = Vector3.right * 10f;
                Physics2D.SyncTransforms();

                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Idle, "No target must remain idle.");
                boss.SetTarget(target.transform);
                machine.Tick(0.02f);
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Move && boss.Body.linearVelocity.x > 0f &&
                    boss.Body.gravityScale == 0f && boss.Body.freezeRotation,
                    "Distant targets must cause top-view movement.");

                target.transform.position = Vector3.right;
                Physics2D.SyncTransforms();
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Skill && skills.Current == first &&
                    boss.Body.linearVelocity == Vector2.zero, "First skill must start and stop chasing.");
                machine.Tick(0.05f);
                Require(targetHealth.CurrentHealth == 1000f, "Windup must not apply damage.");
                machine.Tick(0.16f);
                Require(targetHealth.CurrentHealth == 990f && boss.CurrentState == BossStateType.Recovery,
                    "Multiple colliders must take one hit before recovery.");
                Require(first.CooldownRemaining > 0f, "Completed skills must retain their cooldown.");
                machine.Tick(1f);
                Require(skills.Current == second && boss.CurrentState == BossStateType.Skill,
                    "Identical skill component types must rotate independently.");

                target.SetActive(false);
                machine.Tick(0.2f);
                Require(boss.CurrentState == BossStateType.Idle && !second.IsRunning &&
                    targetHealth.CurrentHealth == 990f, "Losing the target during windup must cancel damage.");
                target.SetActive(true);
                boss.RestartBattle();
                machine.Tick(0.02f);
                health.TakeDamage(100f);
                machine.Tick(1f);
                Require(boss.CurrentState == BossStateType.Death && !skills.IsRunning &&
                    boss.Body.linearVelocity == Vector2.zero && targetHealth.CurrentHealth == 990f,
                    "Death must interrupt an active skill and remain terminal.");

                health.ResetHealth(100f);
                boss.RestartBattle();
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Skill && skills.Current == first,
                    "Explicit battle restart must reset the rotation and cooldowns.");
                Invoke(boss, "OnDisable");
                Require(!skills.IsRunning && boss.Body.linearVelocity == Vector2.zero,
                    "Disabling a boss must cancel its skill and movement.");
                Invoke(boss, "OnEnable");
                skills.TickCooldowns(100f);
                Require(first.CooldownRemaining == 0f && second.CooldownRemaining == 0f,
                    "Cooldowns must expire without becoming negative.");

                first.enabled = false;
                second.enabled = false;
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Move && !skills.IsRunning,
                    "A boss with no usable skills must continue moving.");

                var dashObject = new GameObject("Dash");
                dashObject.transform.SetParent(root.transform);
                var dash = dashObject.AddComponent<BossDashSkill>();
                Set(dash, "_windup", 0f);
                Set(dash, "_duration", 1f);
                Require((bool)Invoke(dash, "Begin", boss), "Dash must start against an in-range target.");
                Invoke(dash, "Tick", 0.02f);
                Require(boss.Body.linearVelocity.x > 0f, "Dash must move along the target direction.");
                dash.Cancel();
                Require(boss.Body.linearVelocity == Vector2.zero, "Cancelling a dash must stop its velocity.");

                // Exchange the movement strategy without changing the FSM or skills.
                var orbit = modules.AddComponent<BossOrbitMovement>();
                orbit.Initialize(boss);
                orbit.Move(0.02f);
                Require(Mathf.Abs(boss.Body.linearVelocity.y) > 0f && boss.Body.linearVelocity.x < 0f,
                    "Orbit movement must move tangentially and correct its radius.");
                orbit.Stop();
                Debug.Log($"Boss verification passed: {_checks} checks.");
            }
            finally
            {
                if (boss != null)
                    Invoke(boss, "OnDisable");
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(fixture, true);
            }
        }

        private static FieldInfo Field(object instance, string name)
        {
            for (Type type = instance.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                    return field;
            }
            throw new MissingFieldException(instance.GetType().Name, name);
        }

        private static object Get(object instance, string name) => Field(instance, name).GetValue(instance);
        private static void Set(object instance, string name, object value) => Field(instance, name).SetValue(instance, value);

        private static object Invoke(object instance, string name, params object[] args)
        {
            return instance.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(instance, args);
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
