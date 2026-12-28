using System;
using System.IO;
using System.Linq;
using KYM.Players;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    [InitializeOnLoad]
    public static class PunchBarrageVerification
    {
        private const string RunningKey = "KYM.PunchVerification.Running";
        private const string Root = "Assets/Member/Member/KYM/";
        private static int _phase;
        private static float _next;
        private static double _started;
        private static Weapon _weapon;
        private static PunchBarrageModule _module;
        private static PlayerController _player;
        private static Keyboard _keyboard;
        private static bool _addedKeyboard;
        private static TrailRenderer[] _pool;
        private static int _hitCount;
        private static GameObject _target;
        private static SpriteRenderer[] _restingSprites;
        private static bool[] _wasHidden;

        static PunchBarrageVerification()
        {
            EditorApplication.update += Update;
        }

        [MenuItem("Tools/KYM/Verify Punch Barrage (Play Mode)")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(Root + "00.Scenes/TestScene.unity");
            SessionState.SetBool(RunningKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void Update()
        {
            if (!SessionState.GetBool(RunningKey, false) || !EditorApplication.isPlaying || !Application.isPlaying)
                return;
            try
            {
                if (_started == 0d)
                    _started = EditorApplication.timeSinceStartup;
                Require(EditorApplication.timeSinceStartup - _started < 60d, "Verification timed out.");
                if (Time.frameCount < 10 || Time.time < _next)
                    return;

                switch (_phase++)
                {
                    case 0:
                        _player = Object.FindAnyObjectByType<PlayerController>();
                        Require(_player != null, "TestScene needs its player.");
                        _weapon = _player.GetComponentInChildren<Weapon>();
                        _module = _weapon.GetModule<PunchBarrageModule>();
                        Require(_module != null && _weapon.CurrentWeapon.SkillType == WeaponSkillType.PunchBarrage,
                            "Fists must be equipped through Weapon data.");
                        var visualSettings = new SerializedObject(_player.GetModule<PlayerRenderer>());
                        var hands = visualSettings.FindProperty("_handRenderers");
                        Require(hands.arraySize == 2, "Both resting hands must be assigned.");
                        _restingSprites = new SpriteRenderer[]
                        {
                            (SpriteRenderer)hands.GetArrayElementAtIndex(0).objectReferenceValue,
                            (SpriteRenderer)hands.GetArrayElementAtIndex(1).objectReferenceValue,
                            _weapon.GetComponent<SpriteRenderer>()
                        };
                        Require(_restingSprites.All(sprite => sprite != null), "Resting sprites are missing.");
                        _wasHidden = _restingSprites.Select(sprite => sprite.forceRenderingOff).ToArray();
                        _keyboard = Keyboard.current;
                        if (_keyboard == null)
                        {
                            _keyboard = InputSystem.AddDevice<Keyboard>();
                            _addedKeyboard = true;
                        }
                        var aim = _player.GetModule<PlayerRenderer>().transform;
                        _target = new GameObject("Punch verification target", typeof(BoxCollider2D));
                        _target.transform.position = aim.position + aim.up * 1.4f;
                        _target.transform.rotation = aim.rotation;
                        _target.GetComponent<BoxCollider2D>().size = new Vector2(3f, 0.4f);
                        _module.PunchHit += collider =>
                        {
                            Require(!collider.transform.IsChildOf(_player.transform), "A punch hit its wielder.");
                            if (collider.gameObject == _target)
                                _hitCount++;
                        };
                        SetE(true);
                        _next = Time.time + 0.5f;
                        break;
                    case 1:
                        Require(_module.IsUsingSkill, "Holding E did not start the weapon skill.");
                        Require(_restingSprites.All(sprite => sprite.forceRenderingOff),
                            "Resting hands and the equipped fist must be hidden during the rush.");
                        var trails = _player.GetComponentsInChildren<TrailRenderer>(true);
                        _pool = trails;
                        Require(trails.Count(t => t.gameObject.activeSelf) >= 3, "Punches should overlap rapidly.");
                        Require(trails.Count(t => t.gameObject.activeSelf && t.GetComponent<SpriteRenderer>().enabled) >= 20,
                            "The rush should show a dense stream of fists, not just a few punches.");
                        Require(trails.Any(t => t.positionCount >= 2), "Individual punch trails have no geometry.");
                        Require(trails.All(t => t.sharedMaterial != null && t.time > 0f), "Trail setup is missing.");
                        Require(_hitCount >= 2, "Repeated punches did not report target hits.");
                        Capture();
                        SetE(false);
                        _next = Time.time + 0.55f;
                        break;
                    case 2:
                        Require(!_module.IsUsingSkill, "Releasing E did not stop the skill.");
                        Require(_wasHidden.SequenceEqual(_restingSprites.Select(sprite => sprite.forceRenderingOff)),
                            "Releasing E did not restore the previous resting-hand visibility.");
                        Require(_player.GetComponentsInChildren<TrailRenderer>().Length == 0,
                            "Released punches/trails did not return to the pool.");
                        SetE(true);
                        _next = Time.time + 0.25f;
                        break;
                    case 3:
                        Require(_module.IsUsingSkill, "The skill did not restart.");
                        _weapon.ChangeWeapon(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Sword.asset"));
                        Require(!_module.IsUsingSkill, "Weapon switching must stop the barrage immediately.");
                        _next = Time.time + 0.75f;
                        break;
                    case 4:
                        Require(!_weapon.IsChanging && _weapon.CurrentWeapon.SkillType == WeaponSkillType.None,
                            "Sword transition did not finish.");
                        SetE(false);
                        SetE(true);
                        Require(!_module.IsUsingSkill, "A sword must not activate the fist skill.");
                        _weapon.ChangeWeapon(AssetDatabase.LoadAssetAtPath<WeaponDataSO>(Root + "03.GameAssets/Weapons/Fist.asset"));
                        _next = Time.time + 0.75f;
                        break;
                    case 5:
                        Require(!_module.IsUsingSkill, "Switching weapons must not latch an old held input.");
                        SetE(false);
                        SetE(true);
                        _next = Time.time + 0.3f;
                        break;
                    case 6:
                        Require(_module.IsUsingSkill, "Re-equipped fists did not activate.");
                        Require(_pool.SequenceEqual(_player.GetComponentsInChildren<TrailRenderer>(true)),
                            "Repeated use rebuilt the punch pool.");
                        _module.enabled = false;
                        Require(_wasHidden.SequenceEqual(_restingSprites.Select(sprite => sprite.forceRenderingOff)),
                            "Disabling the rush did not restore resting hands.");
                        Require(!_module.IsUsingSkill && _player.GetComponentsInChildren<TrailRenderer>().Length == 0,
                            "Disabling the module left active punches.");
                        Debug.Log("PUNCH_BARRAGE_VERIFICATION_PASSED: equipped weapon data, E hold/release, hand visibility and restoration, dense circle punches, trail geometry, repeated hits, pooling, switching and disable cleanup.");
                        Finish(0);
                        break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish(1);
            }
        }

        private static void SetE(bool held)
        {
            InputSystem.QueueStateEvent(_keyboard, held ? new KeyboardState(Key.E) : new KeyboardState());
            InputSystem.Update();
        }

        private static void Capture()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;
            var camera = Camera.main;
            var target = new RenderTexture(960, 600, 24);
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var texture = new Texture2D(960, 600, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
                texture.Apply();
                Directory.CreateDirectory("Temp/PunchVerification");
                File.WriteAllBytes("Temp/PunchVerification/preview.png", texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(texture);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void Finish(int result)
        {
            SessionState.SetBool(RunningKey, false);
            if (_keyboard != null)
                SetE(false);
            if (_addedKeyboard)
                InputSystem.RemoveDevice(_keyboard);
            if (_target != null)
                Object.Destroy(_target);
            if (Application.isBatchMode)
                EditorApplication.Exit(result);
            else
                EditorApplication.isPlaying = false;
            _phase = 0;
            _started = 0d;
            _hitCount = 0;
        }
    }
}
