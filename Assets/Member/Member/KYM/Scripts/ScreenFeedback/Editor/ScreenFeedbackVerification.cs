using System;
using System.IO;
using System.Reflection;
using GDH;
using GGMLib.CoreLibrary;
using GGMLib.EventSystem;
using KYM.CombatSystem;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace KYM.ScreenFeedbackSystem.Editor
{
    [InitializeOnLoad]
    public static class ScreenFeedbackVerification
    {
        private const string RequestPath = "Temp/ScreenFeedbackVerification/request";
        private static int _checks;

        static ScreenFeedbackVerification()
        {
            EditorApplication.delayCall += RunIfRequested;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                EditorApplication.delayCall += RunIfRequested;
        }

        private static void RunIfRequested()
        {
            if (!File.Exists(RequestPath) || EditorApplication.isPlaying || EditorApplication.isCompiling)
                return;

            File.Delete(RequestPath);
            Run();
        }

        [MenuItem("Tools/KYM/Verify Screen Feedback")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Run screen feedback verification outside Play Mode.");

            Scene scene = EditorSceneManager.NewPreviewScene();
            GameEventChannelSO channel = ScriptableObject.CreateInstance<GameEventChannelSO>();
            _checks = 0;
            try
            {
                var cameraObject = new GameObject("Verification camera", typeof(CinemachineCamera));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<CinemachineCamera>();
                var manager = cameraObject.AddComponent<CameraShakeManager>();
                Set(manager, "_screenFeedbackChannel", channel);
                Invoke(manager, "OnEnable");

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Member/Member/KYM/03.GameAssets/ScreenFeedback/ScreenFeedback.prefab");
                Require(prefab != null, "Default feedback prefab must load.");
                var first = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var second = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var firstEffect = first.GetComponent<CameraShakeFeedbackEffect>();
                var secondEffect = second.GetComponent<CameraShakeFeedbackEffect>();
                Require(new SerializedObject(firstEffect).FindProperty("_screenFeedbackChannel").objectReferenceValue ==
                    AssetDatabase.LoadAssetAtPath<GameEventChannelSO>(ScreenFeedbackSetup.ChannelPath),
                    "Prefab must reference the default channel.");
                Set(firstEffect, "_screenFeedbackChannel", channel);
                Set(secondEffect, "_screenFeedbackChannel", channel);
                var player = first.GetComponent<FeedbackPlayer>();
                Invoke(player, "Awake");
                player.PlayAllFeedbacks();
                Require(manager.ActiveShakeCount == 1, "FeedbackPlayer must route through ScreenFeedback and the channel.");
                player.PlayAllFeedbacks();
                Require(manager.ActiveShakeCount == 1, "Repeated requests from one effect must restart, not stack.");
                second.GetComponent<ScreenFeedback>().CreateFeedback();
                Require(manager.ActiveShakeCount == 2, "Independent effects must overlap.");
                player.StopAllFeedbacks();
                Require(manager.ActiveShakeCount == 1, "Stopping one feedback must preserve the other.");
                Invoke(secondEffect, "OnDisable");
                Require(manager.ActiveShakeCount == 0, "Disabling an effect must cancel its shake.");

                CameraShakeSettings settings = CameraShakeSettings.Default;
                settings.Duration = 1f;
                manager.Shake(first, settings);
                Advance(manager, 0f, 0.25f);
                Require(manager.ActiveShakeCount == 1, "Unscaled shake must survive until its duration expires.");
                Vector3 earlyOffset = Get<Vector3>(manager, "_positionOffset");
                Require(earlyOffset.sqrMagnitude > 0f, "Shake must generate a position offset.");
                Advance(manager, 0f, 0.75f);
                Require(manager.ActiveShakeCount == 0 && Get<Vector3>(manager, "_positionOffset") == Vector3.zero,
                    "Unscaled shake must expire during hit stop without leaving an offset.");

                settings.UseUnscaledTime = false;
                manager.Shake(first, settings);
                Advance(manager, 0f, 2f);
                Require(manager.ActiveShakeCount == 1, "Scaled shake must pause when scaled delta time is zero.");
                Advance(manager, 1f, 0f);
                Require(manager.ActiveShakeCount == 0, "Scaled shake must expire when game time advances.");

                settings.Frequency = 0f;
                manager.Shake(first, settings);
                float initialMagnitude = Get<Vector3>(manager, "_positionOffset").magnitude;
                Advance(manager, 0.5f, 0.5f);
                Require(Mathf.Abs(Get<Vector3>(manager, "_positionOffset").magnitude - initialMagnitude * 0.5f) < 0.0001f,
                    "Amplitude must fade with the remaining lifetime.");

                settings.PositionAmplitude = Vector2.one * 100f;
                settings.RotationAmplitude = 100f;
                manager.Shake(first, settings);
                manager.Shake(second, settings);
                Require(Get<Vector3>(manager, "_positionOffset").magnitude <= 0.5001f &&
                    Mathf.Abs(Get<float>(manager, "_rotationOffset")) <= 5.0001f, "Combined shake must be limited.");

                CameraState state = CameraState.Default;
                state.RawPosition = new Vector3(3f, 4f, -10f);
                state.RawOrientation = Quaternion.Euler(0f, 0f, 30f);
                state.PositionCorrection = Vector3.one;
                Vector3 baseline = state.RawPosition;
                Vector3 transformBefore = cameraObject.transform.position;
                Vector3 expected = Vector3.one + state.GetCorrectedOrientation() * Get<Vector3>(manager, "_positionOffset");
                manager.InvokePostPipelineStageCallback(camera, CinemachineCore.Stage.Body, ref state, 0.016f);
                Require(state.PositionCorrection == Vector3.one, "Shake must only modify the Noise stage.");
                manager.InvokePostPipelineStageCallback(camera, CinemachineCore.Stage.Noise, ref state, 0.016f);
                Require(Vector3.Distance(state.PositionCorrection, expected) < 0.0001f &&
                    state.RawPosition == baseline && cameraObject.transform.position == transformBefore,
                    "Noise must add camera-local corrections without changing tracking or existing corrections.");
                Require(Quaternion.Angle(state.OrientationCorrection,
                    Quaternion.AngleAxis(Get<float>(manager, "_rotationOffset"), Vector3.forward)) < 0.001f,
                    "Rotation shake must be applied to the Cinemachine state.");

                Object.DestroyImmediate(second);
                Advance(manager, 0f, 0f);
                Require(manager.ActiveShakeCount == 1, "Destroyed sources must be removed.");
                Invoke(manager, "OnDisable");
                channel.RaiseEvent(new CameraShakeRequestedEvent(first, settings));
                Require(manager.ActiveShakeCount == 0, "Disable must clear shakes and unsubscribe from the channel.");
                Invoke(manager, "OnEnable");
                channel.RaiseEvent(new CameraShakeRequestedEvent(first, settings));
                Require(manager.ActiveShakeCount == 1, "Re-enable must restore event subscriptions.");
                settings.Duration = 0f;
                manager.Shake(first, settings);
                Require(manager.ActiveShakeCount == 0, "Zero duration must stop an existing request without adding one.");

                player.PlayAllFeedbacks();
                Invoke(first.GetComponent<ScreenFeedback>(), "OnDisable");
                Require(manager.ActiveShakeCount == 0, "Disabling the ScreenFeedback must stop its effects.");
                firstEffect.enabled = false;
                player.PlayAllFeedbacks();
                Require(manager.ActiveShakeCount == 0, "Disabled effect components must not play.");

                VerifyManagedHitFeedback(scene, manager, channel);
                VerifyTestSceneConnection();
                WriteResult($"PASS: {_checks} screen feedback checks.");
            }
            catch (Exception exception)
            {
                WriteResult("FAIL: " + exception);
                throw;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(channel);
            }
        }

        private static void VerifyManagedHitFeedback(Scene scene, CameraShakeManager cameraManager, GameEventChannelSO channel)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Member/Member/KYM/03.GameAssets/ScreenFeedback/ScreenFeedbackManager.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var manager = instance.GetComponent<ScreenFeedbackManager>();
            var feedback = instance.GetComponent<ScreenFeedback>();
            var effect = instance.GetComponent<CameraShakeFeedbackEffect>();
            Require(new SerializedObject(manager).FindProperty("_hitFeedback").objectReferenceValue == feedback,
                "Screen manager must own the hit feedback.");
            Set(manager, "_screenFeedbackChannel", channel);
            Set(effect, "_screenFeedbackChannel", channel);
            Invoke(manager, "OnEnable");
            try
            {
                channel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
                Require(cameraManager.ActiveShakeCount == 1, "A hit request must play the manager's feedback.");
                manager.StopHitFeedback();
                Require(cameraManager.ActiveShakeCount == 0, "The screen manager must stop its own feedback.");
                manager.PlayHitFeedback();
                Require(cameraManager.ActiveShakeCount == 1, "Hit feedback must also be directly callable.");
                Invoke(manager, "OnDisable");
                channel.RaiseEvent(new HitScreenFeedbackRequestedEvent());
                Require(cameraManager.ActiveShakeCount == 0, "Disabled manager must unsubscribe and stop its feedback.");
                Invoke(manager, "OnEnable");
                VerifyAttackRequests(cameraManager, channel);
            }
            finally
            {
                Invoke(manager, "OnDisable");
                Object.DestroyImmediate(instance);
            }
        }

        private static void VerifyAttackRequests(CameraShakeManager cameraManager, GameEventChannelSO channel)
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(fixture);
                var attacker = new GameObject("Text feedback attacker", typeof(TextWeaponDamageModule));
                attacker.transform.position = new Vector3(30000f, 30000f, 0f);
                var caster = attacker.GetComponent<TextWeaponDamageModule>();
                caster.Initialize(null);
                Set(caster, "_screenFeedbackChannel", channel);
                var visual = new GameObject("Text bounds", typeof(MeshRenderer));
                visual.transform.SetParent(attacker.transform, false);
                visual.transform.localPosition = Vector3.up;
                var renderer = visual.GetComponent<MeshRenderer>();
                renderer.localBounds = new Bounds(Vector3.zero, Vector3.one);
                var target = new GameObject("Damage receiver", typeof(BoxCollider2D), typeof(HealthModule));
                target.transform.position = attacker.transform.position + Vector3.up;
                var health = target.GetComponent<HealthModule>();
                health.ResetHealth(10f);
                Physics2D.SyncTransforms();
                caster.BeginAttack();
                Require(caster.Cast(renderer) == 1 && health.CurrentHealth == 5f && cameraManager.ActiveShakeCount == 1,
                    "A text hit must request screen feedback.");
                cameraManager.StopAllShakes();
                Require(caster.Cast(renderer) == 0 && cameraManager.ActiveShakeCount == 0,
                    "A target can only take one hit per swing.");
                caster.BeginAttack();
                Require(caster.Cast(renderer) == 1 && health.IsDead && cameraManager.ActiveShakeCount == 1,
                    "A lethal text hit must request screen feedback.");
                cameraManager.StopAllShakes();
                caster.BeginAttack();
                Require(caster.Cast(renderer) == 0 && cameraManager.ActiveShakeCount == 0,
                    "Dead targets must not request feedback.");
                target.SetActive(false);
                caster.BeginAttack();
                Require(caster.Cast(renderer) == 0 && cameraManager.ActiveShakeCount == 0,
                    "An empty swing must not request feedback.");
            }
            finally
            {
                EditorSceneManager.CloseScene(fixture, true);
                if (previous.IsValid() && previous.isLoaded)
                    SceneManager.SetActiveScene(previous);
            }
        }

        private static void VerifyTestSceneConnection()
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/Member/Member/KYM/00.Scenes/TestScene.unity");
            try
            {
                CameraShakeManager manager = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "FollowCam")
                        manager = root.GetComponent<CameraShakeManager>();
                }
                Require(manager != null && manager.GetComponent<CinemachineCamera>() != null,
                    "TestScene FollowCam must have a CameraShakeManager.");
                Require(new SerializedObject(manager).FindProperty("_screenFeedbackChannel").objectReferenceValue ==
                    AssetDatabase.LoadAssetAtPath<GameEventChannelSO>(ScreenFeedbackSetup.ChannelPath),
                    "TestScene camera must use the default channel.");
                ScreenFeedbackManager screenManager = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.TryGetComponent(out ScreenFeedbackManager found))
                        screenManager = found;
                }
                Require(screenManager != null && new SerializedObject(screenManager)
                    .FindProperty("_hitFeedback").objectReferenceValue != null,
                    "TestScene must contain the central screen manager and its hit feedback.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Get<T>(object target, string field)
        {
            return (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static void Invoke(object target, string method)
        {
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        }

        private static void Advance(CameraShakeManager manager, float scaled, float unscaled)
        {
            typeof(CameraShakeManager).GetMethod("AdvanceShakes", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(manager, new object[] { scaled, unscaled });
        }

        private static void Require(bool condition, string message)
        {
            _checks++;
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void WriteResult(string message)
        {
            Directory.CreateDirectory("Temp/ScreenFeedbackVerification");
            File.WriteAllText("Temp/ScreenFeedbackVerification/result.txt", message);
            Debug.Log(message);
        }
    }
}
