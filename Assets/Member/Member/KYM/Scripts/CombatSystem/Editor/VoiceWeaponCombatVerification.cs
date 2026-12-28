using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GDH;
using GGMLib.AnimateSystem;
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
    public static class VoiceWeaponCombatVerification
    {
        private const string Root = "Assets/Member/Member/KYM/";
        private const string DirectoryPath = "Temp/VoiceWeaponVerification";
        private static readonly List<Object> Temporary = new List<Object>();
        private static int _checks;

        static VoiceWeaponCombatVerification()
        {
            if (File.Exists(DirectoryPath + "/request"))
                EditorApplication.update += TryRunRequested;
        }

        private static void TryRunRequested()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating)
                return;
            EditorApplication.update -= TryRunRequested;
            string request = DirectoryPath + "/request";
            if (!File.Exists(request))
                return;
            File.Delete(request);
            Run();
        }

        [MenuItem("Tools/KYM/Verify Voice Weapon Combat")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                return;
            Scene previous = SceneManager.GetActiveScene();
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            float previousScale = Time.timeScale;
            _checks = 0;
            try
            {
                Time.timeScale = 1f;
                SceneManager.SetActiveScene(fixture);
                var sword = Data("Sword");
                var hammer = Data("Hammer");
                var spear = Data("Spear");
                var fist = Data("Fist");
                var sourceObject = new GameObject("Inactive microphone source");
                sourceObject.SetActive(false);
                var voice = sourceObject.AddComponent<VoiceWeapon>();
                voice.enabled = false;
                sourceObject.SetActive(true);

                var visualObject = new GameObject("Visual", typeof(Animator), typeof(PlayerRenderer), typeof(AgentTrigger));
                visualObject.transform.position = new Vector3(10400f, 10000f, 0f);
                var hand = new GameObject("RightHand");
                hand.transform.SetParent(visualObject.transform, false);
                new GameObject("LeftHand").transform.SetParent(visualObject.transform, false);
                var renderer = visualObject.GetComponent<PlayerRenderer>();
                var animator = visualObject.GetComponent<Animator>();
                Set(renderer, "_animator", animator);
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    Root + "01.Graphics/Animations/Player/Visual.controller");
                var weaponObject = new GameObject("Weapon", typeof(SpriteRenderer));
                weaponObject.transform.SetParent(hand.transform, false);
                var weapon = weaponObject.AddComponent<MeleeWeapon>();
                Set(weaponObject.GetComponent<WeaponFragmentModule>(), "_fragmentMaterial",
                    AssetDatabase.LoadAssetAtPath<Material>(Root + "01.Graphics/Materials/WeaponFragments.mat"));
                Set(weapon, "_initialWeapon", hammer);
                Invoke(typeof(MeleeWeapon), weapon, "Awake");
                Invoke(typeof(MeleeWeapon), weapon, "OnDisable");
                Invoke(typeof(MeleeWeapon), weapon, "OnEnable");
                animator.Rebind();
                animator.Update(0f);

                var bridge = new GameObject("Combat").AddComponent<VoiceWeaponCombatModule>();
                Set(bridge, "_voiceSource", voice);
                Set(bridge, "_weapon", weapon);
                Set(bridge, "_renderer", renderer);
                Bind(bridge, new[] { sword, hammer, spear, fist, fist });
                bridge.Initialize(weapon);

                voice.onStartSound.Invoke("칼");
                Require(weapon.IsChanging && weapon.CurrentWeapon == hammer && bridge.PendingAttackCount == 1,
                    "Sword recognition did not queue an equip and one attack.");
                Tick(bridge);
                Require(!weapon.IsAttacking, "Attacked before the transformation reached its ready threshold.");
                voice.onEndSound.Invoke("칼");
                Require(bridge.PendingAttackCount == 1, "Silence cancelled the recognized one-shot command.");
                float duration = (float)typeof(Weapon).GetField("_changeDuration", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(weapon);
                float ready = (float)typeof(Weapon).GetField("_attackReadyProgress", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(weapon);
                SetElapsed(weapon, duration * (ready - 0.01f));
                Tick(bridge);
                Require(!weapon.IsAttacking && weapon.AttackWeapon == null,
                    "Transformation enabled an attack before the configured threshold.");
                SetElapsed(weapon, duration * Mathf.Min(1f, ready + 0.001f));
                Tick(bridge);
                Require(weapon.IsChanging && weapon.CurrentWeapon == hammer && weapon.AttackWeapon == sword &&
                    weapon.CurrentComboStep == 1 && bridge.PendingAttackCount == 0,
                    "The incoming sword did not attack while its fragments were still assembling.");
                animator.Update(0f);
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName(sword.ComboAttacks[0].ParamName),
                    "Voice sword command did not use its Animator.Play state.");

                var victimRoot = new GameObject("Voice attack damage receiver", typeof(Weapon), typeof(BoxCollider2D));
                for (int layer = 0; layer < 32; layer++)
                {
                    if ((sword.DamageLayers.value & (1 << layer)) == 0)
                        continue;
                    victimRoot.layer = layer;
                    break;
                }
                victimRoot.transform.position = visualObject.transform.position + Vector3.up * 1.1f;
                victimRoot.GetComponent<BoxCollider2D>().size = Vector2.one * 0.2f;
                var health = new GameObject("HealthModule").AddComponent<HealthModule>();
                health.transform.SetParent(victimRoot.transform, false);
                health.ResetHealth(100f);
                Physics2D.SyncTransforms();
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "01.Graphics/Animations/Player/SwordSwing.anim");
                AnimationEvent hit = Array.Find(clip.events, evt => evt.functionName == nameof(AgentTrigger.AttackEventTrigger));
                Require(hit != null, "Existing sword clip is missing its hit event.");
                animator.Update(hit.time + 1f / 60f);
                Require(health.CurrentHealth == 100f - sword.AttackDamage,
                    "Transforming attack did not use the incoming sword's real damage.");
                Quaternion attackRotation = weapon.transform.localRotation;
                CompleteChanges(weapon);
                Require(weapon.IsAttacking && weapon.CurrentWeapon == sword &&
                    Quaternion.Angle(attackRotation, weapon.transform.localRotation) < 0.01f,
                    "Finishing assembly reset the attack or overwrote the animated weapon rotation.");

                voice.onStartSound.Invoke("칼");
                voice.onStartSound.Invoke("칼");
                Tick(bridge);
                Require(bridge.PendingAttackCount == 0 && weapon.CurrentComboStep == 1,
                    "Recognition during an attack queued an unwanted automatic combo.");
                Require(!weapon.TryAttack(), "Mouse input during an attack was buffered.");
                renderer.CompleteAnimationPlayback();
                Tick(bridge);
                Require(!weapon.IsAttacking, "A stored input automatically started the next combo.");
                voice.onStartSound.Invoke("칼");
                Require(weapon.CurrentComboStep == 2 && bridge.PendingAttackCount == 0,
                    "A fresh recognition inside the completion window did not continue the combo.");
                renderer.CompleteAnimationPlayback();
                voice.onStartSound.Invoke("칼");
                Require(weapon.CurrentComboStep == 1 && bridge.PendingAttackCount == 0,
                    "A fresh recognition did not wrap the combo.");
                renderer.CompleteAnimationPlayback();
                object sequence = typeof(MeleeWeapon).GetField("_combo", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(weapon);
                sequence.GetType().GetField("_deadline", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(sequence, (double)Time.time - 1d);
                voice.onStartSound.Invoke("칼");
                Require(weapon.CurrentComboStep == 1, "Recognition after the combo window did not restart at the first attack.");
                renderer.CompleteAnimationPlayback();
                Tick(bridge);
                Require(!weapon.IsAttacking, "Voice bridge repeated attacks without another recognition.");

                voice.onStartSound.Invoke("망치");
                voice.onStartSound.Invoke("창");
                Require(bridge.RequestedWeapon == spear && bridge.PendingAttackCount == 1,
                    "Changing recognized type did not replace older pending attacks.");
                AdvanceChange(weapon);
                Tick(bridge);
                Require(weapon.IsChanging && !weapon.IsAttacking,
                    "Started an obsolete hammer attack between queued equip transitions.");
                CompleteChanges(weapon);
                Tick(bridge);
                Require(weapon.CurrentWeapon == spear && weapon.CurrentComboStep == 1,
                    "Latest spear recognition did not equip and attack.");
                animator.Update(0f);
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName(spear.ComboAttacks[0].ParamName),
                    "Spear did not use its own attack state.");
                voice.onEndSound.Invoke("창");
                Require(weapon.IsAttacking && weapon.CurrentWeapon == spear,
                    "Sound end unequipped the weapon or cancelled its accepted attack.");
                renderer.CompleteAnimationPlayback();

                voice.onStartSound.Invoke("기관총");
                voice.onStartSound.Invoke("");
                Tick(bridge);
                Require(bridge.PendingAttackCount == 0 && weapon.CurrentWeapon == spear && !weapon.IsAttacking,
                    "Unmapped/empty labels changed the equipped weapon.");
                Time.timeScale = 0f;
                voice.onStartSound.Invoke("망치");
                Require(bridge.PendingAttackCount == 0 && !weapon.IsChanging, "Paused gameplay accepted a voice attack.");
                Time.timeScale = 1f;

                bridge.enabled = false;
                Invoke(typeof(VoiceWeaponCombatModule), bridge, "OnDisable");
                voice.onStartSound.Invoke("칼");
                Require(bridge.PendingAttackCount == 0 && !weapon.IsChanging, "Disabled bridge kept its voice subscription.");
                bridge.enabled = true;
                Invoke(typeof(VoiceWeaponCombatModule), bridge, "OnEnable");
                Invoke(typeof(VoiceWeaponCombatModule), bridge, "OnEnable");
                voice.onStartSound.Invoke("칼");
                Require(bridge.PendingAttackCount == 1, "Repeated enable registered duplicate listeners.");
                CompleteChanges(weapon);
                Tick(bridge);
                Require(weapon.CurrentWeapon == sword && weapon.IsAttacking, "Re-enabled voice bridge did not attack.");
                renderer.CompleteAnimationPlayback();

                voice.onStartSound.Invoke("망치");
                CompleteChanges(weapon);
                Tick(bridge);
                Require(weapon.CurrentWeapon == hammer && weapon.IsAttacking, "Hammer recognition did not equip and attack.");
                animator.Update(0f);
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName(hammer.ComboAttacks[0].ParamName),
                    "Hammer did not use its own attack state.");
                renderer.CompleteAnimationPlayback();

                voice.onStartSound.Invoke("칼");
                weapon.ChangeWeapon(spear);
                CompleteChanges(weapon);
                Tick(bridge);
                Require(weapon.CurrentWeapon == spear && bridge.PendingAttackCount == 0 && !weapon.IsAttacking,
                    "A manual equip override caused an obsolete voice attack.");
                voice.onStartSound.Invoke("칼");
                SetElapsed(weapon, duration * Mathf.Min(1f, ready + 0.001f));
                Tick(bridge);
                Require(weapon.IsChanging && weapon.IsAttacking, "Could not start another transforming attack.");
                voice.onStartSound.Invoke("망치");
                Require(!weapon.IsAttacking && weapon.AttackWeapon == null && bridge.RequestedWeapon == hammer,
                    "A newer weapon command did not cancel the obsolete transforming attack.");
                CompleteChanges(weapon);
                Tick(bridge);
                Require(weapon.CurrentWeapon == hammer && weapon.CurrentComboStep == 1,
                    "Replacing a transforming attack did not restart with the latest weapon's first attack.");
                renderer.CompleteAnimationPlayback();

                Require(fist.SkillType == WeaponSkillType.None && fist.ComboAttacks.Count == 1 &&
                    fist.ComboAttacks[0].ParamName == "Base Layer.RightPunch",
                    "Fist must use the authored punch state through normal melee.");
                voice.onStartSound.Invoke("퍽");
                SetElapsed(weapon, duration * Mathf.Min(1f, ready + 0.001f));
                Tick(bridge);
                Require(weapon.IsAttacking && weapon.AttackWeapon == fist && bridge.PendingAttackCount == 0,
                    "퍽 did not start a fist melee attack during the incoming transformation.");
                animator.Update(0f);
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.RightPunch"),
                    "Fist did not use the existing RightPunch Animator state.");
                voice.onStartSound.Invoke("주먹");
                voice.onStartSound.Invoke("퍽");
                voice.onEndSound.Invoke("주먹");
                Require(weapon.IsAttacking && bridge.PendingAttackCount == 0,
                    "Fist aliases buffered extra attacks or sound end cancelled the punch.");
                health.ResetHealth(100f);
                for (int layer = 0; layer < 32; layer++)
                {
                    if ((fist.DamageLayers.value & (1 << layer)) == 0) continue;
                    victimRoot.layer = layer;
                    break;
                }
                victimRoot.transform.position = visualObject.transform.position +
                    visualObject.transform.rotation * (Vector3)fist.OverlapOffset;
                var duplicate = new GameObject("Second fist target collider", typeof(BoxCollider2D));
                duplicate.layer = victimRoot.layer;
                duplicate.transform.SetParent(victimRoot.transform, false);
                duplicate.GetComponent<BoxCollider2D>().size = Vector2.one * 0.2f;
                Physics2D.SyncTransforms();
                AnimationClip punchClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    Root + "01.Graphics/Animations/Player/RightPunch.anim");
                AnimationEvent punchHit = Array.Find(punchClip.events,
                    evt => evt.functionName == nameof(AgentTrigger.AttackEventTrigger));
                float advanceToPunchHit = punchHit != null ? punchHit.time + 1f / 60f :
                    punchClip.length * Mathf.Min(1f, fist.AttackHitNormalizedTime + 0.02f);
                Invoke(typeof(PlayerRenderer), renderer, "LateUpdate");
                animator.Update(advanceToPunchHit);
                Invoke(typeof(MeleeWeapon), weapon, "Update");
                Require(health.CurrentHealth == 100f - fist.AttackDamage,
                    "Fist overlap must damage a multi-collider target exactly once.");
                Invoke(typeof(MeleeWeapon), weapon, "Update");
                Require(health.CurrentHealth == 100f - fist.AttackDamage,
                    "The fist dealt repeated damage from one voice command.");
                renderer.CompleteAnimationPlayback();
                CompleteChanges(weapon);
                Tick(bridge);
                Require(!weapon.IsAttacking, "A held recognition automatically repeated the punch.");
                voice.onStartSound.Invoke("주먹");
                Require(weapon.IsAttacking && weapon.CurrentWeapon == fist,
                    "The model's actual 주먹 label did not trigger a fresh fist attack.");
                renderer.CancelAnimationPlayback();
                Require(!voice.enabled && voice.modelJson == null, "Verification must not activate microphone recognition.");
                VerifyScene();
                VerifyWeaponIdles();
                VerifyEditPreview();
                WriteResult($"VOICE_WEAPON_VERIFICATION_PASSED: {_checks} assertions; transforming attacks, incoming damage, fresh-input combos, 퍽/주먹 fist aliases, authored punch state, one overlap hit per punch, per-weapon idles, edit preview, silence, pause, disable/rebind. Microphone was not started.");
            }
            catch (Exception exception)
            {
                WriteResult("VOICE_WEAPON_VERIFICATION_FAILED: " + exception);
                Debug.LogException(exception);
            }
            finally
            {
                EditorSceneManager.CloseScene(fixture, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                Time.timeScale = previousScale;
                foreach (Object temporary in Temporary)
                    if (temporary != null) Object.DestroyImmediate(temporary);
                Temporary.Clear();
            }
        }

        private static WeaponDataSO Data(string name)
        {
            var data = Object.Instantiate(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/" + name + ".asset"));
            Temporary.Add(data);
            return data;
        }

        private static void VerifyWeaponIdles()
        {
            // Empty in-memory states verify state selection without creating animation clips or assets.
            var controller = new AnimatorController();
            Temporary.Add(controller);
            controller.AddLayer("Base Layer");
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            Temporary.Add(machine);
            foreach (string name in new[] { "Idle", "SwordIdle", "HammerIdle", "Attack" })
                Temporary.Add(machine.AddState(name));
            var visual = new GameObject("Weapon idle verification", typeof(Animator), typeof(PlayerRenderer));
            var animator = visual.GetComponent<Animator>();
            var renderer = visual.GetComponent<PlayerRenderer>();
            Set(renderer, "_animator", animator);
            animator.runtimeAnimatorController = controller;
            animator.Rebind();
            animator.Update(0f);
            WeaponDataSO sword = Data("Sword");
            WeaponDataSO hammer = Data("Hammer");
            Set(sword, "_idleAnimation", IdleParam("Base Layer.SwordIdle"));
            Set(hammer, "_idleAnimation", IdleParam("Base Layer.HammerIdle"));
            var weaponObject = new GameObject("Idle weapon", typeof(SpriteRenderer), typeof(Weapon));
            weaponObject.transform.SetParent(visual.transform, false);
            var weapon = weaponObject.GetComponent<Weapon>();
            Set(weaponObject.GetComponent<WeaponFragmentModule>(), "_fragmentMaterial",
                AssetDatabase.LoadAssetAtPath<Material>(Root + "01.Graphics/Materials/WeaponFragments.mat"));
            Set(weapon, "_initialWeapon", sword);
            Invoke(typeof(Weapon), weapon, "Awake");
            animator.Update(0f);
            Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.SwordIdle") && !renderer.IsPlayingAnimation,
                "Initial weapon idle was missing or blocked attacks.");
            Require(renderer.TryPlayAnimation("Base Layer.Attack"), "Weapon idle prevented an attack.");
            animator.Update(0f);
            weapon.ChangeWeapon(hammer);
            CompleteChanges(weapon);
            animator.Update(0f);
            Require(renderer.IsPlayingAnimation && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack"),
                "Changing the idle interrupted an active animation.");
            renderer.CompleteAnimationPlayback();
            animator.Update(0f);
            Require(!renderer.IsPlayingAnimation && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.HammerIdle"),
                "Attack did not return to the current weapon's idle.");
            weapon.transform.localRotation = Quaternion.Euler(0f, 0f, 37f);
            Invoke(typeof(Weapon), weapon, "LateUpdate");
            Require(Quaternion.Angle(weapon.transform.localRotation, Quaternion.Euler(0f, 0f, 37f)) < 0.01f,
                "Equipped rotation overwrote the weapon-specific idle motion.");
            animator.Play("Base Layer.Idle");
            animator.Update(0f);
            Invoke(typeof(PlayerRenderer), renderer, "LateUpdate");
            animator.Update(0f);
            Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.HammerIdle"),
                "A fixed Animator Idle transition replaced the selected weapon idle.");
            renderer.SetIdleAnimation(null);
            animator.Update(0f);
            Require(!renderer.HasWeaponIdleAnimation && !renderer.IsPlayingAnimation &&
                animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"), "Empty idle did not fall back to the default.");
        }

        private static AnimParamSO IdleParam(string stateName)
        {
            var param = ScriptableObject.CreateInstance<AnimParamSO>();
            Temporary.Add(param);
            var settings = new SerializedObject(param);
            settings.FindProperty("<ParamName>k__BackingField").stringValue = stateName;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return param;
        }

        private static void VerifyEditPreview()
        {
            WeaponDataSO sword = Data("Sword");
            WeaponDataSO hammer = Data("Hammer");
            var settings = new SerializedObject(hammer);
            settings.FindProperty("_equippedLocalEulerAngles").vector3Value = new Vector3(0f, 0f, 73f);
            settings.FindProperty("_color").colorValue = Color.cyan;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var item = new GameObject("Inactive edit preview", typeof(SpriteRenderer), typeof(Weapon));
            item.SetActive(false);
            Weapon weapon = item.GetComponent<Weapon>();
            SpriteRenderer sprite = item.GetComponent<SpriteRenderer>();
            Set(weapon, "_initialWeapon", sword);
            WeaponEditPreview.RefreshWeapon(weapon);
            Require(sprite.sprite == sword.Sprite && Quaternion.Angle(item.transform.localRotation, sword.EquippedLocalRotation) < 0.01f,
                "Initial Weapon did not immediately update sprite and rotation in Edit Mode.");
            Set(weapon, "_initialWeapon", hammer);
            WeaponEditPreview.RefreshWeapon(weapon);
            Require(sprite.sprite == hammer.Sprite && sprite.color == Color.cyan &&
                Quaternion.Angle(item.transform.localRotation, hammer.EquippedLocalRotation) < 0.01f,
                "Swapping the SO retained the previous weapon's appearance.");
            settings.Update();
            settings.FindProperty("_sprite").objectReferenceValue = sword.Sprite;
            settings.FindProperty("_color").colorValue = Color.green;
            settings.FindProperty("_equippedLocalEulerAngles").vector3Value = new Vector3(0f, 0f, -38f);
            settings.ApplyModifiedPropertiesWithoutUndo();
            WeaponEditPreview.ScheduleRefresh();
            typeof(WeaponEditPreview).GetMethod("Update", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
            Require(sprite.sprite == sword.Sprite && sprite.color == Color.green &&
                Quaternion.Angle(item.transform.localRotation, hammer.EquippedLocalRotation) < 0.01f,
                "Editor update did not synchronize SO edits on an inactive weapon.");
            bool wasAnimating = AnimationMode.InAnimationMode();
            try
            {
                if (!wasAnimating) AnimationMode.StartAnimationMode();
                Set(weapon, "_initialWeapon", sword);
                WeaponEditPreview.RefreshWeapon(weapon);
                Require(sprite.sprite == sword.Sprite && sprite.color == sword.Color &&
                    Quaternion.Angle(item.transform.localRotation, sword.EquippedLocalRotation) < 0.01f,
                    "Unrelated animation preview blocked this weapon's appearance update.");
            }
            finally
            {
                if (!wasAnimating) AnimationMode.StopAnimationMode();
            }
            Set(weapon, "_initialWeapon", null);
            WeaponEditPreview.RefreshWeapon(weapon);
            Require(sprite.sprite == null && sprite.color == Color.white &&
                Quaternion.Angle(item.transform.localRotation, Quaternion.identity) < 0.01f,
                "Clearing Initial Weapon retained a stale sprite/rotation.");
            Require(weapon.CurrentWeapon == null && !weapon.IsChanging,
                "Authoring preview initialized runtime weapon state or started a transition.");
        }

        private static void Bind(VoiceWeaponCombatModule bridge, WeaponDataSO[] weapons)
        {
            var settings = new SerializedObject(bridge);
            SerializedProperty bindings = settings.FindProperty("_bindings");
            bindings.arraySize = weapons.Length;
            string[] labels = { "칼", "망치", "창", "퍽", "주먹" };
            for (int i = 0; i < weapons.Length; i++)
            {
                SerializedProperty binding = bindings.GetArrayElementAtIndex(i);
                binding.FindPropertyRelative("_label").stringValue = labels[i];
                binding.FindPropertyRelative("_weapon").objectReferenceValue = weapons[i];
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Tick(VoiceWeaponCombatModule bridge) => Invoke(typeof(VoiceWeaponCombatModule), bridge, "Update");

        private static void AdvanceChange(Weapon weapon)
        {
            SetElapsed(weapon, 100f);
            Invoke(typeof(Weapon), weapon, "Update");
        }

        private static void SetElapsed(Weapon weapon, float value) =>
            typeof(Weapon).GetField("_elapsed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(weapon, value);

        private static void CompleteChanges(Weapon weapon)
        {
            int steps = 0;
            while (weapon.IsChanging && steps++ < 8) AdvanceChange(weapon);
            Require(!weapon.IsChanging, "Weapon change queue did not settle.");
        }

        private static void Invoke(Type type, object target, string method)
        {
            type.GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }

        private static void Set(Object target, string name, Object value)
        {
            var settings = new SerializedObject(target);
            settings.FindProperty(name).objectReferenceValue = value;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void VerifyScene()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(Root + "00.Scenes/TestScene.unity");
            try
            {
                GameObject player = Array.Find(scene.GetRootGameObjects(), obj => obj.name == "Player");
                GameObject manager = Array.Find(scene.GetRootGameObjects(), obj => obj.name == "VoiceManager");
                var bridge = player != null ? player.transform.Find("Combat").GetComponent<VoiceWeaponCombatModule>() : null;
                Require(bridge != null && manager != null, "Voice combat module/manager is missing from TestScene.");
                var settings = new SerializedObject(bridge);
                Require(settings.FindProperty("_voiceSource").objectReferenceValue == manager.GetComponent<VoiceWeapon>(),
                    "The bridge must use the existing team voice source.");
                SerializedProperty bindings = settings.FindProperty("_bindings");
                Require(bindings.arraySize >= 5, "Voice weapon mappings, including fist aliases, are missing.");
                WeaponDataSO fist = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Fist.asset");
                foreach (string label in new[] { "퍽", "주먹" })
                {
                    bool mapped = false;
                    for (int i = 0; i < bindings.arraySize; i++)
                    {
                        SerializedProperty binding = bindings.GetArrayElementAtIndex(i);
                        mapped |= binding.FindPropertyRelative("_label").stringValue == label &&
                            binding.FindPropertyRelative("_weapon").objectReferenceValue == fist;
                    }
                    Require(mapped, $"Scene label '{label}' is not bound to Fist.");
                }
                Require(!manager.GetComponent<VoiceWeaponDisplay>().enabled,
                    "The empty display-only adapter must not compete with the game weapon.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void WriteResult(string message)
        {
            Directory.CreateDirectory(DirectoryPath);
            File.WriteAllText(DirectoryPath + "/result.txt", message);
            Debug.Log(message);
        }
    }
}
