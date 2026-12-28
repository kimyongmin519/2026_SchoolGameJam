using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GDH;
using KYM.Players;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    [InitializeOnLoad]
    public static class OverlapDamageCasterVerification
    {
        private const string ResultDirectory = "Temp/OverlapDamageVerification";
        private const string RequestPath = ResultDirectory + "/request";
        private static readonly List<GameObject> Targets = new List<GameObject>();
        private static readonly List<WeaponDataSO> ExtraData = new List<WeaponDataSO>();
        private static Vector3 _origin;
        private static int _checks;

        static OverlapDamageCasterVerification()
        {
            EditorApplication.delayCall += RunIfRequested;
        }

        private static void RunIfRequested()
        {
            if (File.Exists(RequestPath) && !EditorApplication.isPlaying && !EditorApplication.isCompiling)
            {
                File.Delete(RequestPath);
                Run();
            }
        }

        [MenuItem("Tools/KYM/Verify Overlap Damage")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Run overlap verification outside Play Mode.");
                return;
            }

            Scene previous = SceneManager.GetActiveScene();
            Scene verification = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            WeaponDataSO data = null;
            WeaponDataSO other = null;
            _checks = 0;
            Targets.Clear();
            try
            {
                SceneManager.SetActiveScene(verification);
                _origin = new Vector3(10000f, 10000f, 0f);
                data = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(
                    "Assets/Member/Member/KYM/03.GameAssets/Weapons/Sword.asset"));
                Set(data, "_attackDamage", 10f);
                Set(data, "_knockbackForce", 2.3f);
                Set(data, "_overlapShape", (int)WeaponOverlapShape.Box);
                Set(data, "_overlapOffset", new Vector2(0f, 1f));
                Set(data, "_overlapSize", new Vector2(2f, 2f));
                Set(data, "_equippedLocalEulerAngles", Vector3.zero);
                var attacker = new GameObject("Overlap verification attacker", typeof(SpriteRenderer), typeof(Weapon));
                attacker.transform.position = _origin;
                var weapon = attacker.GetComponent<Weapon>();
                Set(weapon, "_initialWeapon", data);
                typeof(Weapon).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(weapon, null);
                var caster = attacker.GetComponent<OverlapDamageCaster>();
                var selfHealth = new GameObject("Attacker health").AddComponent<HealthModule>();
                selfHealth.transform.SetParent(attacker.transform, false);
                selfHealth.ResetHealth(100f);
                attacker.AddComponent<BoxCollider2D>();

                HealthModule victim = Target(new Vector2(0f, 1f), true);
                HealthModule outside = Target(new Vector2(0f, 5f));
                HealthModule filtered = Target(new Vector2(0f, 1f));
                filtered.transform.parent.gameObject.layer = 2;
                HealthModule dead = Target(new Vector2(0.3f, 1f));
                dead.TakeDamage(100f);
                var obstacle = new GameObject("No damage receiver", typeof(BoxCollider2D));
                obstacle.transform.position = _origin + Vector3.up;
                Targets.Add(obstacle);
                int damagedEvents = 0;
                int deathEvents = 0;
                Vector2 knockback = Vector2.zero;
                victim.OnDamaged += (_, force) => { damagedEvents++; knockback = force; };
                victim.OnDeath += () => deathEvents++;
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast() == 1, "Expected one unique receiver despite multiple colliders.");
                Require(Mathf.Approximately(victim.CurrentHealth, 90f), "Team HealthModule did not lose 10 HP.");
                Require(damagedEvents == 1 && Mathf.Abs(knockback.magnitude - 2.3f) < 0.001f && knockback.y > 0f,
                    "Team damage event or knockback was not delivered.");
                Require(caster.Cast() == 0 && victim.CurrentHealth == 90f, "Duplicate cast damaged twice in one attack.");
                Require(selfHealth.CurrentHealth == 100f, "The attacker damaged itself.");
                Require(outside.CurrentHealth == 100f && filtered.CurrentHealth == 100f, "Range/layer filtering failed.");
                caster.BeginAttack();
                Require(caster.Cast() == 1 && victim.CurrentHealth == 80f, "A later attack could not damage again.");
                caster.CancelAttack();
                Require(caster.Cast() == 0, "Cancelled attack still dealt damage.");
                Set(data, "_attackDamage", 100f);
                caster.BeginAttack();
                Require(caster.Cast() == 1 && victim.IsDead && victim.CurrentHealth == 0f && deathEvents == 1,
                    "Lethal damage did not reach the team's death event.");
                caster.BeginAttack();
                Require(caster.Cast() == 0 && deathEvents == 1, "Dead receivers were damaged again.");

                DisableTargets();
                Set(data, "_attackDamage", 10f);
                Set(data, "_overlapShape", (int)WeaponOverlapShape.Circle);
                Set(data, "_overlapRadius", 0.4f);
                HealthModule circle = Target(new Vector2(0f, 1f));
                HealthModule circleOutside = Target(new Vector2(0.9f, 1f));
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast() == 1 && circle.CurrentHealth == 90f && circleOutside.CurrentHealth == 100f,
                    "Circle overlap is incorrect.");

                DisableTargets();
                Set(data, "_overlapShape", (int)WeaponOverlapShape.Box);
                Set(data, "_overlapSize", new Vector2(0.6f, 1.8f));
                attacker.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                HealthModule rotated = Target(new Vector2(-1f, 0f));
                HealthModule unrotated = Target(new Vector2(0f, 1f));
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast() == 1 && rotated.CurrentHealth == 90f && unrotated.CurrentHealth == 100f,
                    "Origin rotation/offset did not rotate the overlap.");

                DisableTargets();
                attacker.transform.rotation = Quaternion.identity;
                Set(data, "_overlapShape", (int)WeaponOverlapShape.Capsule);
                Set(data, "_overlapOffset", new Vector2(0f, 1.3f));
                Set(data, "_overlapSize", new Vector2(0.6f, 2.2f));
                HealthModule capsule = Target(new Vector2(0f, 2.2f));
                HealthModule capsuleOutside = Target(new Vector2(0.8f, 1.3f));
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast() == 1 && capsule.CurrentHealth == 90f && capsuleOutside.CurrentHealth == 100f,
                    "Capsule overlap is incorrect.");

                DisableTargets();
                Set(data, "_overlapShape", (int)WeaponOverlapShape.Box);
                Set(data, "_overlapSize", new Vector2(20f, 20f));
                var crowd = new List<HealthModule>();
                for (int i = 0; i < 70; i++)
                    crowd.Add(Target(new Vector2((i % 10) - 4f, (i / 10) - 2f), true));
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast() == 70, "The overlap truncated a large group or double-counted child colliders.");
                foreach (HealthModule health in crowd)
                    Require(health.CurrentHealth == 90f, "Crowd health reduction was incorrect.");

                other = Object.Instantiate(data);
                caster.BeginAttack();
                weapon.ChangeWeapon(other);
                Require(caster.Cast() == 0, "Changing weapons did not cancel an active damage cast.");
                VerifyMeleeAndRush();
                WriteResult($"OVERLAP_DAMAGE_VERIFICATION_PASSED: {_checks} assertions; real HealthModule HP reduction, damage/death events, sibling health resolution, self/dead/layer filtering, circle/box/capsule, rotated ranges, deduplication, 70-target crowd, cancellation, real Animator attack events, rush cadence independent of fist density.");
            }
            catch (Exception exception)
            {
                WriteResult("OVERLAP_DAMAGE_VERIFICATION_FAILED: " + exception);
                Debug.LogException(exception);
            }
            finally
            {
                EditorSceneManager.CloseScene(verification, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
                if (data != null) Object.DestroyImmediate(data);
                if (other != null) Object.DestroyImmediate(other);
                foreach (WeaponDataSO extra in ExtraData)
                    if (extra != null) Object.DestroyImmediate(extra);
                ExtraData.Clear();
                Targets.Clear();
            }
        }

        private static void VerifyMeleeAndRush()
        {
            DisableTargets();
            _origin = new Vector3(10100f, 10000f, 0f);
            PlayerRenderer visual = Visual();
            var meleeData = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(
                "Assets/Member/Member/KYM/03.GameAssets/Weapons/Sword.asset"));
            ExtraData.Add(meleeData);
            Set(meleeData, "_attackDamage", 10f);
            Set(meleeData, "_overlapOffset", Vector2.up);
            Set(meleeData, "_overlapSize", Vector2.one * 2f);
            MeleeWeapon melee = EquippedWeapon(visual, meleeData);
            Animator animator = visual.GetComponent<Animator>();
            AnimationClip attackClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/Member/Member/KYM/01.Graphics/Animations/Player/SwordSwing.anim");
            AnimationEvent hitEvent = Array.Find(attackClip.events,
                animationEvent => animationEvent.functionName == nameof(AgentTrigger.AttackEventTrigger));
            Require(hitEvent != null, "The existing SwordSwing clip needs its attack event for this integration check.");
            float advanceToHit = hitEvent.time + 1f / 60f;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Member/Member/KYM/01.Graphics/Animations/Player/Visual.controller");
            animator.Rebind();
            animator.Update(0f);
            HealthModule target = Target(Vector2.up, true);
            int emittedAttackEvents = 0;
            visual.GetComponent<AgentTrigger>().OnAttackEvent += () => emittedAttackEvents++;
            Physics2D.SyncTransforms();
            Require(melee.TryAttack(), "Melee attack did not start through Animator.Play.");
            animator.Update(0f);
            animator.Update(advanceToHit);
            Require(target.CurrentHealth == 90f,
                $"Real attack Animation Event did not reach HealthModule. HP={target.CurrentHealth}, events={emittedAttackEvents}, attacking={melee.IsAttacking}, origin={visual.transform.position}, stateTime={animator.GetCurrentAnimatorStateInfo(0).normalizedTime}.");
            visual.GetComponent<AgentTrigger>().AttackEventTrigger();
            Require(target.CurrentHealth == 90f, "Repeated animation events duplicated one swing's damage.");
            melee.ResetCombo();
            visual.GetComponent<AgentTrigger>().AttackEventTrigger();
            Require(target.CurrentHealth == 90f, "A cancelled melee attack dealt damage.");
            Require(melee.TryAttack(), "Melee could not restart after cancellation.");
            animator.Update(0f);
            animator.Update(advanceToHit);
            Require(target.CurrentHealth == 80f, "The next melee attack did not create a fresh damage session.");
            melee.ResetCombo();

            DisableTargets();
            _origin = new Vector3(10200f, 10000f, 0f);
            PlayerRenderer rushVisual = Visual();
            var fistData = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(
                "Assets/Member/Member/KYM/03.GameAssets/Weapons/Fist.asset"));
            ExtraData.Add(fistData);
            // The equipped fist now uses normal melee. Keep this legacy rush fixture explicit.
            var rushSettings = new SerializedObject(fistData);
            rushSettings.FindProperty("_skillType").intValue = (int)WeaponSkillType.PunchBarrage;
            rushSettings.ApplyModifiedPropertiesWithoutUndo();
            Set(fistData, "_attackDamage", 1f);
            Set(fistData, "_rushDamageInterval", 0.1f);
            var fistObject = new GameObject("Weapon", typeof(SpriteRenderer), typeof(PunchBarrageModule));
            fistObject.transform.SetParent(rushVisual.transform.Find("RightHand"), false);
            var rush = fistObject.GetComponent<PunchBarrageModule>();
            Set(rush, "_trailMaterial", AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Member/Member/KYM/01.Graphics/Materials/PunchTrail.mat"));
            Set(rush, "_windup", 0f);
            var fist = fistObject.AddComponent<MeleeWeapon>();
            Set(fist, "_initialWeapon", fistData);
            typeof(MeleeWeapon).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(fist, null);
            HealthModule rushTarget = Target(Vector2.up, true);
            Physics2D.SyncTransforms();
            MethodInfo tick = typeof(PunchBarrageModule).GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
            fist.SetSkillHeld(true);
            tick.Invoke(rush, new object[] { 0.05f });
            Require(rushTarget.CurrentHealth == 99f, "Rush did not deal its first overlap hit.");
            tick.Invoke(rush, new object[] { 0.05f });
            Require(rushTarget.CurrentHealth == 99f, "Rush damaged more frequently than its configured interval.");
            tick.Invoke(rush, new object[] { 0.05f });
            Require(rushTarget.CurrentHealth == 98f, "Rush did not repeat damage after the interval.");
            Set(rush, "_punchesPerInterval", 12);
            tick.Invoke(rush, new object[] { 0.05f });
            tick.Invoke(rush, new object[] { 0.05f });
            Require(rushTarget.CurrentHealth == 97f, "Increasing visual fist density changed the damage rate.");
            fist.SetSkillHeld(false);
            tick.Invoke(rush, new object[] { 0.5f });
            Require(rushTarget.CurrentHealth == 97f, "Released rush dealt damage from lingering visual fists.");
        }

        private static PlayerRenderer Visual()
        {
            var root = new GameObject("Visual", typeof(Animator), typeof(PlayerRenderer), typeof(AgentTrigger));
            root.transform.position = _origin;
            new GameObject("RightHand").transform.SetParent(root.transform, false);
            new GameObject("LeftHand").transform.SetParent(root.transform, false);
            var visual = root.GetComponent<PlayerRenderer>();
            Set(visual, "_animator", root.GetComponent<Animator>());
            return visual;
        }

        private static MeleeWeapon EquippedWeapon(PlayerRenderer visual, WeaponDataSO data)
        {
            var root = new GameObject("Weapon", typeof(SpriteRenderer));
            root.transform.SetParent(visual.transform.Find("RightHand"), false);
            var weapon = root.AddComponent<MeleeWeapon>();
            Set(weapon, "_initialWeapon", data);
            typeof(MeleeWeapon).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(weapon, null);
            typeof(MeleeWeapon).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(weapon, null);
            typeof(MeleeWeapon).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(weapon, null);
            return weapon;
        }

        private static HealthModule Target(Vector2 offset, bool duplicateCollider = false)
        {
            var root = new GameObject("Damage receiver owner", typeof(Weapon), typeof(BoxCollider2D));
            root.transform.position = _origin + (Vector3)offset;
            root.GetComponent<BoxCollider2D>().size = Vector2.one * 0.2f;
            Targets.Add(root);
            var healthObject = new GameObject("Sibling HealthModule");
            healthObject.transform.SetParent(root.transform, false);
            var health = healthObject.AddComponent<HealthModule>();
            health.ResetHealth(100f);
            if (duplicateCollider)
            {
                var hitbox = new GameObject("Additional hitbox", typeof(BoxCollider2D));
                hitbox.transform.SetParent(root.transform, false);
                hitbox.GetComponent<BoxCollider2D>().size = Vector2.one * 0.2f;
            }
            return health;
        }

        private static void DisableTargets()
        {
            foreach (GameObject target in Targets)
                target.SetActive(false);
        }

        private static void Set(Object target, string name, object value)
        {
            var settings = new SerializedObject(target);
            SerializedProperty property = settings.FindProperty(name);
            switch (value)
            {
                case Object reference: property.objectReferenceValue = reference; break;
                case float number: property.floatValue = number; break;
                case int integer: property.intValue = integer; break;
                case Vector2 vector2: property.vector2Value = vector2; break;
                case Vector3 vector3: property.vector3Value = vector3; break;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void WriteResult(string message)
        {
            Directory.CreateDirectory(ResultDirectory);
            File.WriteAllText(ResultDirectory + "/result.txt", message);
            Debug.Log(message);
        }
    }
}
