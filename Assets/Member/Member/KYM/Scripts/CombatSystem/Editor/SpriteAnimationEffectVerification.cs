using System;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    public static class SpriteAnimationEffectVerification
    {
        private const string AssetRoot = "Assets/Member/Member/KYM/";

        [MenuItem("Tools/KYM/Verify Sprite Animation Effect")]
        public static void Run()
        {
            var root = new GameObject("Effect verification") { hideFlags = HideFlags.HideAndDontSave };
            var child = new GameObject("Reusable effect");
            child.transform.SetParent(root.transform);
            var clip = new AnimationClip();
            var controller = new AnimatorController();
            AnimatorStateMachine machine = null;
            AnimatorState state = null;
            var texture = new Texture2D(2, 2);
            var first = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            var last = Sprite.Create(texture, new Rect(1, 1, 1, 1), Vector2.zero);
            try
            {
                controller.AddLayer("Base Layer");
                machine = controller.layers[0].stateMachine;
                state = machine.AddState("SwingEffect");
                machine.defaultState = state;
                state.motion = clip;
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
                    new[]
                    {
                        new ObjectReferenceKeyframe { time = 0f, value = first },
                        new ObjectReferenceKeyframe { time = 0.5f, value = last }
                    });

                var effect = child.AddComponent<SpriteAnimationEffect>();
                var animator = child.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                var renderer = child.GetComponent<SpriteRenderer>();
                child.SetActive(false);
                Require(effect.TryPlay(), "An initially inactive effect must play.");
                Require(child.activeSelf && effect.IsPlaying, "Play must activate the reusable child.");
                Require(renderer.sprite == first, "Play must immediately apply the first sprite.");
                animator.Update(0.3f);
                Require(animator.GetCurrentAnimatorStateInfo(0).normalizedTime > 0.1f,
                    "Playback must advance.");

                Require(effect.TryPlay(), "A repeated request must restart the effect.");
                Require(animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 0.01f && renderer.sprite == first,
                    "Restart must reset both time and sprite.");
                animator.speed = 0f;
                animator.Update(2f);
                child.SendMessage("LateUpdate");
                Require(effect.IsPlaying, "A paused Animator must not expire via a fixed timer.");
                animator.speed = 2f;
                animator.Update(0.3f);
                child.SendMessage("LateUpdate");
                Require(!child.activeSelf && !effect.IsPlaying, "Completion must deactivate the child.");

                Require(effect.TryPlay(), "A completed effect must be reusable.");
                effect.Stop();
                Require(!child.activeSelf && !effect.IsPlaying, "Stop must hide the effect immediately.");
                Require(root.GetComponentsInChildren<SpriteAnimationEffect>(true).Length == 1,
                    "Playback must reuse the original instance.");
                VerifyScene();
                Debug.Log("Sprite animation effect verification passed: first frame, restart, speed, completion, reuse and scene wiring.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(controller);
                if (state != null)
                    Object.DestroyImmediate(state);
                if (machine != null)
                    Object.DestroyImmediate(machine);
                Object.DestroyImmediate(clip);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(last);
                Object.DestroyImmediate(texture);
            }
        }

        private static void VerifyScene()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                AssetRoot + "01.Graphics/Animations/Player/SwordSwing.anim");
            Require(Array.Exists(AnimationUtility.GetAnimationEvents(clip),
                evt => evt.functionName == nameof(AgentTrigger.AttackEventTrigger) && Mathf.Abs(evt.time - 0.13333334f) < 0.001f),
                "The swing clip must contain the effect Animation Event.");

            var scene = EditorSceneManager.OpenPreviewScene(AssetRoot + "00.Scenes/TestScene.unity");
            try
            {
                GameObject player = Array.Find(scene.GetRootGameObjects(), obj => obj.name == "Player");
                Require(player != null, "TestScene must contain Player.");
                Transform visual = player.transform.Find("Visual");
                Require(visual != null && visual.GetComponent<AgentTrigger>() != null &&
                    visual.GetComponent<Animator>() != null, "The event receiver must share the swing Animator object.");
                var module = visual.Find("VFX").GetComponent<VfxModule>();
                var effect = module.GetComponentInChildren<SpriteAnimationEffect>(true);
                Require(effect != null && !effect.gameObject.activeSelf, "The stored effect must start inactive.");
                var settings = new SerializedObject(module);
                Require(settings.FindProperty("_swingEffect").objectReferenceValue == effect,
                    "VfxModule must reference its stored effect.");
                Require(effect.GetComponent<Animator>().runtimeAnimatorController != null,
                    "The effect Animator must have its prepared Controller.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
