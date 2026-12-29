using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GDH;
using KYM.Players;
using Member.Member.KYM.Scripts.Agents;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    public static class TextWeaponVerification
    {
        private static int _checks;

        [MenuItem("Tools/KYM/Verify Text Weapon")]
        public static void Run()
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            float timeScale = Time.timeScale;
            _checks = 0;
            try
            {
                SceneManager.SetActiveScene(fixture);
                Time.timeScale = 1f;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Member/Member/KYM/03.GameAssets/Prefabs/TextWeapon.prefab");
                Require(prefab != null, "Text weapon prefab must load.");
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fixture);
                var visual = new GameObject("Visual", typeof(Animator), typeof(AgentTrigger), typeof(PlayerRenderer));
                visual.transform.position = new Vector3(20000f, 20000f, 0f);
                var hand = new GameObject("RightHand");
                hand.transform.SetParent(visual.transform, false);
                new GameObject("LeftHand").transform.SetParent(visual.transform, false);
                root.transform.SetParent(hand.transform, false);
                var animator = visual.GetComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    "Assets/Member/Member/KYM/01.Graphics/Animations/Player/Visual.controller");
                var playerRenderer = visual.GetComponent<PlayerRenderer>();
                Set(playerRenderer, "_animator", animator);
                typeof(PlayerRenderer).GetField("_agentTrigger", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(playerRenderer, visual.GetComponent<AgentTrigger>());
                Invoke(playerRenderer, "OnEnable");
                animator.Rebind();
                AdvanceAnimator(animator, 0f);
                var weapon = root.GetComponent<TextWeaponModule>();
                weapon.Initialize(null);
                Require(weapon.CurrentText == "김용민", "Initial Korean word must be equipped.");
                var text = root.GetComponentInChildren<TextMesh>();
                var renderer = text.GetComponent<MeshRenderer>();
                Require(text.text == "김용민" && !text.richText, "Injection must display literal text.");
                Require(text.font.HasCharacter('김') && text.font.HasCharacter('용') && text.font.HasCharacter('민'),
                    "Default font must contain Korean glyphs.");
                Invoke(weapon, "LateUpdate");
                Require(renderer.bounds.size.magnitude > 0.1f && renderer.bounds.size.magnitude < 4f,
                    "Text must have usable world bounds.");

                var target = new GameObject("Target", typeof(BoxCollider2D), typeof(HealthModule));
                target.transform.position = renderer.bounds.center;
                target.AddComponent<BoxCollider2D>();
                var health = target.GetComponent<HealthModule>();
                health.ResetHealth(30f);
                var selfCollider = root.AddComponent<BoxCollider2D>();
                var selfHealth = root.AddComponent<HealthModule>();
                selfHealth.ResetHealth(30f);
                Physics2D.SyncTransforms();
                var damage = root.GetComponent<TextWeaponDamageModule>();
                damage.BeginAttack();
                Require(damage.Cast(renderer) == 1 && health.CurrentHealth == 25f,
                    "A text hit must apply damage once across multiple colliders.");
                Require(damage.Cast(renderer) == 0 && selfHealth.CurrentHealth == 30f,
                    "Duplicate and self hits must be ignored.");
                damage.CancelAttack();
                Require(damage.Cast(renderer) == 0, "Cancelled swings must not damage.");
                damage.BeginAttack();
                Require(damage.Cast(renderer) == 1 && health.CurrentHealth == 20f,
                    "The next swing must hit the target again.");
                target.transform.position += Vector3.right * 20f;
                Physics2D.SyncTransforms();
                damage.BeginAttack();
                Require(damage.Cast(renderer) == 0, "Targets outside the letters must not be hit.");

                Require(weapon.TryAttack() && weapon.CurrentComboStep == 1 && !weapon.TryAttack(),
                    "Sword combo must start at step one and ignore active attack input.");
                AdvanceAnimator(animator, 0.05f);
                Invoke(playerRenderer, "LateUpdate");
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("SwordSwing"),
                    "First attack must play the original SwordSwing state.");
                target.transform.position = renderer.bounds.center;
                Physics2D.SyncTransforms();
                visual.GetComponent<AgentTrigger>().AttackEventTrigger();
                visual.GetComponent<AgentTrigger>().AttackEventTrigger();
                Require(health.CurrentHealth == 15f, "The original attack event must apply one text hit.");
                var lateTarget = new GameObject("Late swing target", typeof(BoxCollider2D), typeof(HealthModule));
                var lateHealth = lateTarget.GetComponent<HealthModule>();
                lateHealth.ResetHealth(30f);
                lateTarget.transform.position = renderer.bounds.center;
                Physics2D.SyncTransforms();
                Invoke(weapon, "LateUpdate");
                Invoke(weapon, "LateUpdate");
                Require(lateHealth.CurrentHealth == 25f && health.CurrentHealth == 15f,
                    "A target entering after the attack event must be hit, once per swing.");
                lateHealth.ResetHealth(30f);
                weapon.CancelAttack();
                Invoke(weapon, "LateUpdate");
                Require(lateHealth.CurrentHealth == 30f, "Cancelled attacks must stop continuous detection.");
                Require(weapon.TryAttack(), "A new swing must restart detection after cancellation.");
                AdvanceAnimator(animator, 0.05f);
                Invoke(playerRenderer, "LateUpdate");
                lateTarget.transform.position = renderer.bounds.center;
                Physics2D.SyncTransforms();
                Time.timeScale = 0f;
                Invoke(weapon, "LateUpdate");
                Require(lateHealth.CurrentHealth == 30f, "Paused swings must not detect hits.");
                Time.timeScale = 1f;
                Invoke(weapon, "LateUpdate");
                Require(lateHealth.CurrentHealth == 25f, "Resumed swings must detect overlaps without a hit event.");
                int finishedCount = 0;
                playerRenderer.AnimationPlaybackFinished += _ => finishedCount++;
                Require(!weapon.IsComboWindowOpen && !weapon.TryAttack(),
                    "Input before the full swing must be rejected without buffering.");
                AdvanceAnimator(animator, 0.26f);
                Invoke(playerRenderer, "LateUpdate");
                Require(weapon.IsComboWindowOpen && weapon.CurrentComboStep == 1,
                    $"SwordSwing must open the window at 0.3 seconds without auto-chaining early input. " +
                    $"Time={animator.GetCurrentAnimatorStateInfo(0).normalizedTime * animator.GetCurrentAnimatorStateInfo(0).length}, " +
                    $"step={weapon.CurrentComboStep}, window={weapon.IsComboWindowOpen}.");
                var recoveryTarget = new GameObject("Recovery target", typeof(BoxCollider2D), typeof(HealthModule));
                var recoveryHealth = recoveryTarget.GetComponent<HealthModule>();
                recoveryHealth.ResetHealth(30f);
                recoveryTarget.transform.position = renderer.bounds.center;
                Physics2D.SyncTransforms();
                Invoke(weapon, "LateUpdate");
                visual.GetComponent<AgentTrigger>().AttackEventTrigger();
                Require(recoveryHealth.CurrentHealth == 30f,
                    "Recovery must stop both continuous queries and late attack events.");
                Quaternion recoveryPose = hand.transform.localRotation;
                Require(weapon.TryAttack() && weapon.CurrentComboStep == 2 && !weapon.IsComboWindowOpen,
                    "Input during recovery must immediately start combo step two and close its window.");
                Require(playerRenderer.IsPlayingAnimation && finishedCount == 0 &&
                    Quaternion.Angle(recoveryPose, hand.transform.localRotation) < 0.001f,
                    "Chaining must not complete playback or reset the hands through Idle.");
                AdvanceAnimator(animator, 0.05f);
                Invoke(playerRenderer, "LateUpdate");
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("SwordSwing2"),
                    "The second attack must play before the first attack's End time.");
                recoveryTarget.transform.position = renderer.bounds.center;
                Physics2D.SyncTransforms();
                Invoke(weapon, "LateUpdate");
                Invoke(weapon, "LateUpdate");
                Require(recoveryHealth.CurrentHealth == 25f,
                    "Chaining must restart continuous detection and damage each target only once.");
                Require(!weapon.TryAttack(), "Each chained attack must reject input before its own window.");
                Quaternion authoredRotation = root.transform.localRotation;
                Invoke(weapon, "LateUpdate");
                Require(Quaternion.Angle(authoredRotation, root.transform.localRotation) < 0.001f,
                    "Text rendering must preserve the animated RightHand/Weapon rotation.");
                AdvanceAnimator(animator, 0.25f);
                Invoke(playerRenderer, "LateUpdate");
                Require(weapon.IsComboWindowOpen && weapon.CurrentComboStep == 2,
                    "SwordSwing2 must open its own recovery window at 0.2833 seconds.");
                Time.timeScale = 0f;
                Require(!weapon.TryAttack() && weapon.IsComboWindowOpen && weapon.CurrentComboStep == 2,
                    "Paused input must not consume an open combo window.");
                Time.timeScale = 1f;
                Require(weapon.TryAttack() && weapon.CurrentComboStep == 1 && finishedCount == 0,
                    "A fresh recovery input after step two must immediately wrap to step one.");
                AdvanceAnimator(animator, 0.05f);
                Invoke(playerRenderer, "LateUpdate");
                Require(animator.GetCurrentAnimatorStateInfo(0).IsName("SwordSwing"),
                    "Wrapping must replay the first Sword state.");
                AdvanceAnimator(animator, 0.4f);
                Invoke(playerRenderer, "LateUpdate");
                Require(!weapon.IsAttacking && !weapon.IsComboWindowOpen && finishedCount == 1,
                    "Reaching End without input must close the window and reset the combo.");
                Require(weapon.TryAttack() && weapon.CurrentComboStep == 1,
                    "A click immediately after End must start step one without a grace period.");
                weapon.CancelAttack();
                Require(weapon.TryAttack() && !weapon.TryAttack(), "Attacks must not overlap.");
                weapon.SetText("새로운 단어");
                Require(!weapon.IsAttacking && text.text == "새로운 단어", "Changing text must cancel an active swing.");
                weapon.SetText("<b>김용민</b>");
                Require(text.text == "<b>김용민</b>" && !text.richText, "Markup must remain literal.");
                weapon.SetText(new string('김', 80));
                Require(renderer.bounds.size.magnitude <= 3.1f, "Long text must fit the configured maximum length.");
                weapon.SetText("  \n ");
                Require(!renderer.enabled && weapon.TryAttack(), "Empty text must hide and allow fist attacks.");
                weapon.SetText("김용민");
                Time.timeScale = 0f;
                Require(!weapon.TryAttack(), "Paused input must not start attacks.");
                Time.timeScale = 1f;

                var bridge = new GameObject("Voice bridge").AddComponent<VoiceWeaponCombatModule>();
                Set(bridge, "_weapon", weapon);
                bridge.InjectText("어떤 단어든");
                Require(weapon.CurrentText == "어떤 단어든" && weapon.IsAttacking,
                    "Voice injection must accept arbitrary words and start a swing.");
                weapon.CancelAttack();
                bridge.enabled = false;
                bridge.InjectText("무시");
                Require(weapon.CurrentText == "어떤 단어든", "Disabled voice bridge must ignore injection.");

                weapon.SetText("김용민");
                Invoke(weapon, "LateUpdate");
                CapturePreview(renderer);
                VerifyScene();
                string message = $"PASS: {_checks} text weapon checks";
                Directory.CreateDirectory("Logs/TextWeaponVerification");
                File.WriteAllText("Logs/TextWeaponVerification/result.txt", message);
                Debug.Log(message);
            }
            finally
            {
                Time.timeScale = timeScale;
                EditorSceneManager.CloseScene(fixture, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        private static void AdvanceAnimator(Animator animator, float deltaTime)
        {
            // Evaluate a pending Animator.Play before advancing the requested interval.
            animator.Update(0f);
            AnimatorStateInfo previous = animator.GetCurrentAnimatorStateInfo(0);
            animator.Update(deltaTime);
            if (Application.isPlaying)
                return;

            // Replay authored markers in Edit Mode so the menu does not depend on runtime event dispatch.
            AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
            foreach (AnimatorClipInfo info in animator.GetCurrentAnimatorClipInfo(0))
            {
                if (info.clip == null)
                    continue;
                float from = previous.fullPathHash == current.fullPathHash
                    ? previous.normalizedTime * info.clip.length : 0f;
                float to = current.normalizedTime * info.clip.length;
                AgentTrigger trigger = animator.GetComponent<AgentTrigger>();
                foreach (AnimationEvent marker in info.clip.events)
                {
                    if (marker.time <= from || marker.time > to)
                        continue;
                    if (marker.functionName == nameof(AgentTrigger.AttackEventTrigger))
                        trigger.AttackEventTrigger();
                    else if (marker.functionName == nameof(AgentTrigger.ComboWindowOpenTrigger))
                        trigger.ComboWindowOpenTrigger();
                    else if (marker.functionName == nameof(AgentTrigger.AnimationEndTrigger))
                        trigger.AnimationEndTrigger();
                }
            }
        }

        private static void VerifyScene()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/Member/Member/KYM/00.Scenes/TestScene.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                Require(roots.SelectMany(root => root.GetComponentsInChildren<TextWeaponModule>(true)).Count() == 1,
                    "TestScene must have one equipped text weapon.");
                Require(roots.SelectMany(root => root.GetComponentsInChildren<VoiceWeaponCombatModule>(true)).Count() == 1,
                    "TestScene must retain its voice bridge.");
                foreach (GameObject root in roots)
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                        $"Missing script on {child.name}.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void CapturePreview(Renderer renderer)
        {
            var camera = new GameObject("Text preview camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.15f);
            camera.transform.position = renderer.bounds.center + Vector3.back * 10f;
            var target = new RenderTexture(512, 512, 24);
            var pixels = new Texture2D(512, 512, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 512, 512), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory("Logs/TextWeaponVerification");
                File.WriteAllBytes("Logs/TextWeaponVerification/preview.png", pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Invoke(object target, string method)
        {
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
