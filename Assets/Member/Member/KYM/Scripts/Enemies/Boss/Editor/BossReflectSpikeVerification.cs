using System;
using System.Linq;
using System.Reflection;
using GDH;
using KYM.CombatSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KYM.Enemies.Bosses.Editor
{
    public static class BossReflectSpikeVerification
    {
        private static int _checks;

        [MenuItem("Tools/KYM/Verify Reflect Spike Boss")]
        public static void Run()
        {
            BossVerification.Run();
            Scene previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
                return;
            BossSpikePrefabSetup.Create();
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            UnityEngine.Random.State randomState = UnityEngine.Random.state;
            Boss boss = null;
            _checks = 0;
            try
            {
                UnityEngine.Random.InitState(1827);
                SceneManager.SetActiveScene(fixture);
                Vector2 origin = new Vector2(20000f, 20000f);
                var root = new GameObject("Reflect boss", typeof(CircleCollider2D));
                root.transform.position = origin;
                var modules = new GameObject("Modules");
                modules.transform.SetParent(root.transform, false);
                var health = modules.AddComponent<HealthModule>();
                health.ResetHealth(100f);
                var movement = modules.AddComponent<BossReflectMovement>();
                Set(movement, "_wallLayers", (LayerMask)(1 << 8));
                var skills = modules.AddComponent<BossSkillModule>();
                var burstObject = new GameObject("Burst");
                burstObject.transform.SetParent(root.transform, false);
                var burst = burstObject.AddComponent<BossSpikeBurstSkill>();
                var template = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BossSpikePrefabSetup.PrefabPath))
                    .GetComponent<Projectile>();
                template.gameObject.SetActive(false);
                Set(template, "_wallLayers", (LayerMask)(1 << 8));
                Set(template, "_damageLayers", (LayerMask)(1 << 9));
                Set(burst, "_spikePrefab", template);
                Set(burst, "_minimumFlightTime", 0.15f);
                Set(burst, "_maximumFlightTime", 0.3f);
                Set(burst, "_windup", 0.1f);
                Set(burst, "_duration", 0f);
                Set(burst, "_recovery", 0f);
                boss = root.AddComponent<Boss>();
                Set(boss, "_findPlayerAutomatically", false);
                Invoke(boss, "Awake");
                Invoke(boss, "OnEnable");
                var machine = (BossStateMachine)Get(boss, "_stateMachine");
                var target = new GameObject("Target", typeof(CircleCollider2D), typeof(HealthModule));
                target.transform.position = origin + Vector2.right * 100f;
                target.layer = 9;
                HealthModule targetHealth = target.GetComponent<HealthModule>();
                targetHealth.ResetHealth(100f);
                boss.SetTarget(target.transform);

                Collider2D right = Wall("Right", origin + Vector2.right * 2.5f, new Vector2(1f, 20f));
                Wall("Left", origin - Vector2.right * 2.5f, new Vector2(1f, 20f));
                Collider2D top = Wall("Top", origin + Vector2.up * 2.5f, new Vector2(20f, 1f));
                top.gameObject.SetActive(false);
                movement.SetDirection(Vector2.right);
                int reflections = 0;
                movement.Reflected += _ => reflections++;
                float initialDelay = burst.CooldownRemaining;
                Require(initialDelay >= 0.15f && initialDelay <= 0.3f, "First burst must wait a random flight interval.");
                skills.TickCooldowns(100f);
                Require(burst.CooldownRemaining == initialDelay, "Idle must not consume flight time.");

                // Integrate only the fixture boss: never simulate or move objects in the user's other scenes.
                bool stayedInside = true;
                for (int i = 0; i < 240; i++)
                {
                    Physics2D.SyncTransforms();
                    movement.Move(0.02f);
                    boss.Body.position += boss.Body.linearVelocity * 0.02f;
                    stayedInside &= Mathf.Abs(boss.Body.position.x - origin.x) < 1.52f;
                }
                Require(stayedInside, "Repeated reflections must keep the boss inside the walls.");
                Require(reflections >= 4 && Mathf.Approximately(boss.Body.linearVelocity.magnitude, 3f),
                    "Wall reflections must repeat without changing speed.");
                Vector2 savedDirection = movement.Direction;
                movement.Stop();
                Require(movement.Direction == savedDirection && boss.Body.linearVelocity == Vector2.zero,
                    "Stopping must preserve the reflected direction.");

                top.gameObject.SetActive(true);
                boss.Body.position = origin + Vector2.one * 1.48f;
                movement.SetDirection(Vector2.one);
                Physics2D.SyncTransforms();
                movement.Move(0.02f);
                Require(movement.Direction.x < 0f && movement.Direction.y < 0f,
                    "A corner must reflect both approaching wall normals.");
                right.gameObject.layer = 10;
                top.gameObject.SetActive(false);
                boss.Body.position = origin + Vector2.right * 1.48f;
                movement.SetDirection(Vector2.right);
                Physics2D.SyncTransforms();
                movement.Move(0.02f);
                Require(movement.Direction.x > 0f, "Unselected layers must not reflect movement.");
                right.gameObject.layer = 8;

                boss.Body.position = origin;
                movement.SetDirection(new Vector2(1f, 0.65f));
                machine.Tick(0.02f);
                skills.TickCooldowns(initialDelay - 0.01f);
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Move, "The boss must fly before its burst becomes ready.");
                savedDirection = movement.Direction;
                skills.TickCooldowns(0.02f);
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Skill && boss.Body.linearVelocity == Vector2.zero,
                    "Random interval expiry must pause flight even with a distant target.");
                machine.Tick(0.05f);
                Require(Flying(fixture).Length == 0, "Spikes must not appear during windup.");
                machine.Tick(0.06f);
                Projectile[] spikes = Flying(fixture);
                Require(spikes.Length == 12, "A burst must create exactly twelve projectiles.");
                float[] angles = spikes.Select(spike => Mathf.Repeat(
                    Mathf.Atan2(spike.Direction.y, spike.Direction.x) * Mathf.Rad2Deg, 360f)).OrderBy(angle => angle).ToArray();
                Require(Enumerable.Range(0, 12).All(i => Mathf.Abs(
                    Mathf.Repeat(angles[(i + 1) % 12] - angles[i], 360f) - 30f) < 0.01f),
                    "The twelve directions must be evenly spaced by thirty degrees.");
                float nextDelay = burst.CooldownRemaining;
                Require(nextDelay >= 0.15f && nextDelay <= 0.3f && nextDelay != initialDelay,
                    "Each completed burst must sample a new flight interval.");
                skills.TickCooldowns(100f);
                Require(burst.CooldownRemaining == nextDelay, "Recovery must not consume flight time.");
                machine.Tick(0.02f);
                machine.Tick(0.02f);
                Require(boss.CurrentState == BossStateType.Move && movement.Direction == savedDirection &&
                    boss.Body.linearVelocity.sqrMagnitude > 0f, "Flight must resume in its saved direction.");
                foreach (Projectile spike in spikes)
                    Object.DestroyImmediate(spike.gameObject);

                skills.TickCooldowns(100f);
                machine.Tick(0.02f);
                health.TakeDamage(100f);
                machine.Tick(1f);
                Require(boss.CurrentState == BossStateType.Death && Flying(fixture).Length == 0,
                    "Death during the pause must cancel the burst.");

                target.transform.position = origin + Vector2.right * 0.4f;
                target.GetComponent<CircleCollider2D>().radius = 0.1f;
                target.AddComponent<CircleCollider2D>().radius = 0.1f;
                root.layer = 9;
                Physics2D.SyncTransforms();
                Projectile projectile = Spawn(template, boss, origin);
                Invoke(projectile, "OnTriggerEnter2D", root.GetComponent<Collider2D>());
                Require(projectile.IsFlying && health.CurrentHealth == 0f, "Projectiles must ignore their owner.");
                Invoke(projectile, "Tick", 0.04f);
                Require(projectile == null && targetHealth.CurrentHealth == 90f,
                    "A swept projectile must deal damage once despite multiple target colliders.");

                Vector2 lane = origin + Vector2.up * 10f;
                target.transform.position = lane + Vector2.right * 0.8f;
                Wall("Projectile blocker", lane + Vector2.right * 0.4f, new Vector2(0.1f, 1f));
                projectile = Spawn(template, boss, lane);
                Physics2D.SyncTransforms();
                Invoke(projectile, "Tick", 0.2f);
                Require(projectile == null && targetHealth.CurrentHealth == 90f,
                    "A nearer wall must block a spike before it can damage a target behind it.");
                projectile = Spawn(template, boss, origin + Vector2.down * 10f);
                Invoke(projectile, "Tick", 10f);
                Require(projectile == null, "Expired projectiles must be removed.");

                var shooter = new GameObject("Generic shooter");
                var shooterCollider = new GameObject("Shooter hitbox", typeof(BoxCollider2D));
                shooterCollider.transform.SetParent(shooter.transform, false);
                shooterCollider.layer = 9;
                shooter.transform.position = origin + Vector2.down * 20f;
                var genericRoot = new GameObject("Box projectile", typeof(Rigidbody2D));
                genericRoot.transform.position = shooter.transform.position;
                var projectileCollider = new GameObject("Projectile hitbox", typeof(BoxCollider2D));
                projectileCollider.transform.SetParent(genericRoot.transform, false);
                projectileCollider.GetComponent<BoxCollider2D>().size = Vector2.one * 0.1f;
                projectile = genericRoot.AddComponent<Projectile>();
                Set(projectile, "_damageLayers", (LayerMask)(1 << 9));
                projectile.Launch(shooter.transform, Vector2.right);
                Invoke(projectile, "OnTriggerEnter2D", shooterCollider.GetComponent<Collider2D>());
                Require(projectile.IsFlying && projectileCollider.GetComponent<Collider2D>().isTrigger,
                    "An ordinary Transform owner and child box hitbox must be supported and self-ignored.");
                target.transform.position = shooter.transform.position + Vector3.right * 0.3f;
                Physics2D.SyncTransforms();
                Invoke(projectile, "Tick", 0.1f);
                Require(projectile == null && targetHealth.CurrentHealth == 80f,
                    "A generic shooter must damage targets using a non-circular projectile.");
                projectile = Object.Instantiate(template, origin + Vector2.down * 30f, Quaternion.identity);
                projectile.gameObject.SetActive(true);
                projectile.Launch(null, Vector2.up);
                Require(projectile.IsFlying && projectile.Direction == Vector2.up,
                    "Ownerless projectiles must also launch with the supplied direction.");
                Invoke(projectile, "Tick", 10f);
                Debug.Log($"Reflect spike boss verification passed: {_checks} checks.");
            }
            finally
            {
                if (boss != null)
                    Invoke(boss, "OnDisable");
                UnityEngine.Random.state = randomState;
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(fixture, true);
            }
        }

        private static Projectile[] Flying(Scene scene) =>
            Object.FindObjectsByType<Projectile>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(spike => spike.gameObject.scene == scene && spike.IsFlying).ToArray();

        private static Projectile Spawn(Projectile template, Boss owner, Vector2 position)
        {
            Projectile projectile = Object.Instantiate(template, position, Quaternion.identity);
            projectile.gameObject.SetActive(true);
            projectile.Launch(owner.transform, Vector2.right);
            return projectile;
        }

        private static Collider2D Wall(string name, Vector2 position, Vector2 size)
        {
            var wall = new GameObject(name, typeof(BoxCollider2D));
            wall.layer = 8;
            wall.transform.position = position;
            var collider = wall.GetComponent<BoxCollider2D>();
            collider.size = size;
            return collider;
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
        private static object Invoke(object instance, string name, params object[] args) =>
            instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(instance, args);

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
