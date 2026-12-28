using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GDH;
using KYM.Players;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    [InitializeOnLoad]
    public static class GunWeaponVerification
    {
        private const string Root = "Assets/Member/Member/KYM/";
        private const string Request = "Temp/GunWeaponVerification/request";
        private static readonly List<Object> Temporary = new List<Object>();
        private static readonly List<Bullet> Bullets = new List<Bullet>();
        private static int _checks;

        static GunWeaponVerification()
        {
            if (File.Exists(Request))
                EditorApplication.update += RunRequested;
        }

        private static void RunRequested()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            EditorApplication.update -= RunRequested;
            if (!File.Exists(Request))
                return;
            File.Delete(Request);
            Run();
        }

        [MenuItem("Tools/KYM/Verify Gun Weapon")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            Scene previous = SceneManager.GetActiveScene();
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            float previousScale = Time.timeScale;
            _checks = 0;
            try
            {
                SceneManager.SetActiveScene(fixture);
                Time.timeScale = 1f;
                VerifyPrefab("GunExample", false);
                VerifyPrefab("WeaponExample", true);
                VerifySceneBinding();
                WriteResult($"GUN_WEAPON_VERIFICATION_PASSED: {_checks} assertions; animation event, fallback timing, pause, firePoint, facing independent of recoil, one shot, cancellation, muzzle scale, self-hit filtering, swept impact damage, data snapshots, mixed melee/gun owner, voice 총. No animation assets were created or modified; microphone was not started.");
            }
            catch (Exception exception)
            {
                WriteResult("GUN_WEAPON_VERIFICATION_FAILED: " + exception);
                Debug.LogException(exception);
            }
            finally
            {
                foreach (Bullet bullet in Bullets)
                    if (bullet != null) Object.DestroyImmediate(bullet.gameObject);
                Bullets.Clear();
                EditorSceneManager.CloseScene(fixture, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
                foreach (Object item in Temporary)
                    if (item != null) Object.DestroyImmediate(item);
                Temporary.Clear();
                Time.timeScale = previousScale;
            }
        }

        private static void VerifyPrefab(string prefabName, bool transformingMelee)
        {
            var data = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Gun.asset"));
            Temporary.Add(data);
            Require(data.AttackType == WeaponAttackType.Projectile && data.BulletPrefab != null,
                "Gun data must reference a projectile prefab.");
            var controller = new AnimatorController();
            Temporary.Add(controller);
            controller.AddLayer("Base Layer");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            Temporary.Add(machine);
            AnimatorState idle = machine.AddState("Idle");
            AnimatorState shotState = machine.AddState("GunFire");
            Temporary.Add(idle);
            Temporary.Add(shotState);
            machine.defaultState = idle;
            AnimationClip eventClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                Root + "01.Graphics/Animations/Player/SwordSwing.anim");
            AnimationEvent hit = Array.Find(eventClip.events,
                evt => evt.functionName == nameof(AgentTrigger.AttackEventTrigger));
            Require(hit != null && hit.time > 0f, "The existing fixture clip needs its hit event.");
            shotState.motion = eventClip;

            var visual = new GameObject("Gun verification Visual", typeof(Animator), typeof(PlayerRenderer), typeof(AgentTrigger));
            visual.transform.position = new Vector3(transformingMelee ? 20400f : 20000f, 20000f, 0f);
            visual.transform.rotation = Quaternion.Euler(0f, 0f, 31f);
            var hand = new GameObject("RightHand");
            hand.transform.SetParent(visual.transform, false);
            new GameObject("LeftHand").transform.SetParent(visual.transform, false);
            var renderer = visual.GetComponent<PlayerRenderer>();
            var animator = visual.GetComponent<Animator>();
            Set(renderer, "_animator", animator);
            if (transformingMelee)
            {
                var facingSettings = new SerializedObject(renderer);
                facingSettings.FindProperty("_angleOffset").floatValue = 0f;
                facingSettings.ApplyModifiedPropertiesWithoutUndo();
            }
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "03.GameAssets/Prefabs/" + prefabName + ".prefab");
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            item.transform.SetParent(hand.transform, false);
            Weapon weapon = item.GetComponent<Weapon>();
            GunAttackModule gun = item.GetComponentInChildren<GunAttackModule>();
            Require(weapon != null && gun != null && gun.transform != item.transform && gun.FirePoint != null,
                "Gun module and firePoint must be configured on the prefab's children.");
            Set(weapon, "_initialWeapon", data);
            Type weaponType = transformingMelee ? typeof(MeleeWeapon) : typeof(GunWeapon);
            Invoke(weaponType, weapon, "Awake");
            Invoke(weaponType, weapon, "OnEnable");
            gun.Initialize(null); // An unrelated parent initialization must not steal weapon ownership.
            Require(weapon.SupportsPrimaryAttack, "Projectile data did not enable primary fire.");
            int fired = 0;
            bool muzzleCorrect = true;
            gun.BulletFired += bullet =>
            {
                fired++;
                Bullets.Add(bullet);
                muzzleCorrect &= (bullet.transform.position - gun.FirePoint.position).sqrMagnitude < 0.00001f;
                muzzleCorrect &= bullet.transform.parent == null;
            };

            var sourceObject = new GameObject("Inactive gun voice source");
            sourceObject.SetActive(false);
            var voice = sourceObject.AddComponent<VoiceWeapon>();
            voice.enabled = false;
            var bridge = new GameObject("Gun voice binding").AddComponent<VoiceWeaponCombatModule>();
            Set(bridge, "_voiceSource", voice);
            Set(bridge, "_weapon", weapon);
            Set(bridge, "_renderer", renderer);
            var bindingSettings = new SerializedObject(bridge);
            SerializedProperty bindings = bindingSettings.FindProperty("_bindings");
            bindings.arraySize = 1;
            bindings.GetArrayElementAtIndex(0).FindPropertyRelative("_label").stringValue = "총";
            bindings.GetArrayElementAtIndex(0).FindPropertyRelative("_weapon").objectReferenceValue = data;
            bindingSettings.ApplyModifiedPropertiesWithoutUndo();
            bridge.Initialize(weapon);
            voice.onStartSound.Invoke("총");
            Require(weapon.IsAttacking && fired == 0, "Voice fire must start the animation before the event emits a bullet.");
            Require(!weapon.TryAttack(), "An active firing animation accepted another attack.");
            animator.Update(0f);
            Invoke(typeof(PlayerRenderer), renderer, "LateUpdate");
            animator.Update(hit.time + 1f / 120f);
            Require(fired == 1 && muzzleCorrect, "Event did not emit exactly one world-space bullet at firePoint.");
            Bullet first = Bullets[Bullets.Count - 1];
            Vector2 expectedDirection = transformingMelee ? visual.transform.right : visual.transform.up;
            Require(Vector2.Dot(first.Direction, expectedDirection) > 0.9999f,
                "Bullet followed the recoiling gun instead of the player's facing.");
            visual.GetComponent<AgentTrigger>().AttackEventTrigger();
            Require(fired == 1, "A repeated animation event emitted a second shot.");
            renderer.CompleteAnimationPlayback();
            Require(!weapon.IsAttacking, "Finished animation did not release the gun attack lock.");

            // Clone the existing clip only in memory to test a missing event; never write an animation asset.
            AnimationClip fallbackClip = Object.Instantiate(eventClip);
            Temporary.Add(fallbackClip);
            fallbackClip.events = Array.Empty<AnimationEvent>();
            shotState.motion = fallbackClip;
            animator.Rebind();
            animator.Update(0f);
            Require(weapon.TryAttack(), "Fallback attack did not start.");
            animator.Update(0f);
            Invoke(typeof(PlayerRenderer), renderer, "LateUpdate");
            animator.speed = 0f;
            animator.Update(1f);
            Invoke(typeof(GunAttackModule), gun, "Update");
            Require(fired == 1, "A paused animation fired via a fixed timer.");
            animator.speed = 1f;
            animator.Update(fallbackClip.length * Mathf.Max(0f, data.AttackHitNormalizedTime - 0.1f));
            Invoke(typeof(GunAttackModule), gun, "Update");
            Require(fired == 1, "Fallback shot fired before its configured animation time.");
            animator.Update(fallbackClip.length * 0.2f);
            Invoke(typeof(GunAttackModule), gun, "Update");
            Require(fired == 2 && muzzleCorrect, "Missing-event fallback did not fire at the configured animation time.");
            renderer.CompleteAnimationPlayback();

            Require(weapon.TryAttack(), "Could not start the cancellation fixture.");
            weapon.ChangeWeapon(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Sword.asset"));
            visual.GetComponent<AgentTrigger>().AttackEventTrigger();
            Require(!weapon.IsAttacking && fired == 2, "Weapon changing did not cancel the pending shot.");
            Require(!renderer.IsPlayingAnimation, "Cancelling the pending shot left the shared skill lock active.");

            float originalDamage = data.AttackDamage;
            var changedData = new SerializedObject(data);
            changedData.FindProperty("_attackDamage").floatValue = 99f;
            changedData.ApplyModifiedPropertiesWithoutUndo();
            VerifyProjectileImpact(first, visual, originalDamage);
            Bullet expiring = Bullets[Bullets.Count - 1];
            typeof(Bullet).GetField("_remainingLifetime", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(expiring, 0.0001f);
            Invoke(typeof(Bullet), expiring, "FixedUpdate");
            Require(expiring == null, "A projectile survived past its configured lifetime.");
            Require(!voice.enabled && voice.modelJson == null, "Verification started the microphone.");
            bridge.enabled = false;
            Invoke(typeof(VoiceWeaponCombatModule), bridge, "OnDisable");
            Object.DestroyImmediate(bridge.gameObject);
            Object.DestroyImmediate(sourceObject);
            Object.DestroyImmediate(visual);
        }

        private static void VerifyProjectileImpact(Bullet bullet, GameObject visual, float damage)
        {
            var ownerCollider = visual.AddComponent<CircleCollider2D>();
            visual.layer = 6;
            ownerCollider.offset = visual.transform.InverseTransformPoint(bullet.transform.position);
            ownerCollider.radius = 0.1f;
            var target = new GameObject("Bullet target", typeof(Weapon), typeof(BoxCollider2D));
            target.layer = 6;
            target.transform.position = bullet.transform.position + (Vector3)bullet.Direction * 0.2f;
            target.GetComponent<BoxCollider2D>().size = Vector2.one * 0.1f;
            var health = new GameObject("Health").AddComponent<HealthModule>();
            health.transform.SetParent(target.transform, false);
            health.ResetHealth(50f);
            int hits = 0;
            bullet.Hit += (shot, collider) => hits++;
            Physics2D.SyncTransforms();
            Invoke(typeof(Bullet), bullet, "FixedUpdate");
            Require(hits == 1 && health.CurrentHealth == 50f - damage,
                "Swept projectile did not ignore its owner and damage the nearest enemy once using launch data.");
            Require(bullet == null, "Impact did not despawn the bullet.");
            Object.DestroyImmediate(target);
        }

        private static void VerifySceneBinding()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(Root + "00.Scenes/TestScene.unity");
            try
            {
                bool found = false;
                var gunData = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Gun.asset");
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (VoiceWeaponCombatModule bridge in root.GetComponentsInChildren<VoiceWeaponCombatModule>(true))
                    {
                        var settings = new SerializedObject(bridge);
                        SerializedProperty bindings = settings.FindProperty("_bindings");
                        for (int i = 0; i < bindings.arraySize; i++)
                        {
                            SerializedProperty binding = bindings.GetArrayElementAtIndex(i);
                            found |= binding.FindPropertyRelative("_label").stringValue == "총" &&
                                binding.FindPropertyRelative("_weapon").objectReferenceValue == gunData;
                        }
                    }
                }
                Require(found, "TestScene is missing the 총 voice binding.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Set(Object target, string name, Object value)
        {
            var settings = new SerializedObject(target);
            settings.FindProperty(name).objectReferenceValue = value;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Invoke(Type type, object target, string method)
        {
            type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void WriteResult(string message)
        {
            Directory.CreateDirectory("Temp/GunWeaponVerification");
            File.WriteAllText("Temp/GunWeaponVerification/result.txt", message);
            Debug.Log(message);
        }
    }
}
