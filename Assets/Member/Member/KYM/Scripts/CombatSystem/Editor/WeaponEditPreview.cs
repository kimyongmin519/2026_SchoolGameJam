using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KYM.CombatSystem.Editor
{
    // Authoring preview only: never run weapon modules, fragment transitions or combat in Edit Mode.
    [InitializeOnLoad]
    public static class WeaponEditPreview
    {
        private static double _nextRefresh;

        static WeaponEditPreview()
        {
            ObjectChangeEvents.changesPublished += HandleChanges;
            Undo.undoRedoPerformed += ScheduleRefresh;
            EditorApplication.hierarchyChanged += ScheduleRefresh;
            EditorApplication.projectChanged += ScheduleRefresh;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
            EditorApplication.update += Update;
            ScheduleRefresh();
        }

        private static void HandleChanges(ref ObjectChangeEventStream stream)
        {
            if (stream.length > 0)
                ScheduleRefresh();
        }

        private static void HandlePlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                ScheduleRefresh();
        }

        public static void ScheduleRefresh()
        {
            _nextRefresh = 0d;
        }

        private static void Update()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorApplication.timeSinceStartup < _nextRefresh)
                return;
            _nextRefresh = EditorApplication.timeSinceStartup + 0.2d;
            Refresh();
        }

        private static void Refresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;

            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            bool changed = false;
            foreach (Weapon weapon in Resources.FindObjectsOfTypeAll<Weapon>())
            {
                if (weapon == null || EditorUtility.IsPersistent(weapon) || !weapon.gameObject.scene.IsValid() ||
                    !weapon.gameObject.scene.isLoaded ||
                    (EditorSceneManager.IsPreviewScene(weapon.gameObject.scene) &&
                        (stage == null || weapon.gameObject.scene != stage.scene)))
                    continue;
                changed |= Apply(weapon);
            }
            if (changed)
                SceneView.RepaintAll();
        }

        public static void RefreshWeapon(Weapon weapon)
        {
            if (weapon == null || EditorUtility.IsPersistent(weapon) ||
                EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            if (Apply(weapon))
                SceneView.RepaintAll();
        }

        private static bool Apply(Weapon weapon)
        {
            SpriteRenderer sprite = null;
            WeaponFragmentModule fragments = weapon.GetComponent<WeaponFragmentModule>();
            if (fragments != null)
            {
                var settings = new SerializedObject(fragments);
                sprite = settings.FindProperty("_spriteRenderer").objectReferenceValue as SpriteRenderer;
            }
            if (sprite == null)
                sprite = weapon.GetComponent<SpriteRenderer>() ?? weapon.GetComponentInChildren<SpriteRenderer>(true);

            WeaponDataSO data = weapon.InitialWeapon;
            Sprite image = data != null ? data.Sprite : null;
            Color color = data != null ? data.Color : Color.white;
            Quaternion rotation = data != null ? data.EquippedLocalRotation : Quaternion.identity;
            bool changed = false;
            if (sprite != null && !IsAnimated(sprite, "m_Sprite", "") && sprite.sprite != image)
            {
                sprite.sprite = image;
                RecordDerivedChange(sprite);
                changed = true;
            }
            if (sprite != null && !IsAnimated(sprite, "m_Color", "rgba") && sprite.color != color)
            {
                sprite.color = color;
                RecordDerivedChange(sprite);
                changed = true;
            }
            if (!IsAnimated(weapon.transform, "m_LocalRotation", "xyzw") &&
                Quaternion.Angle(weapon.transform.localRotation, rotation) > 0.001f)
            {
                weapon.transform.localRotation = rotation;
                RecordDerivedChange(weapon.transform);
                changed = true;
            }
            return changed;
        }

        private static bool IsAnimated(Component component, string property, string channels)
        {
            if (!AnimationMode.InAnimationMode())
                return false;
            if (AnimationMode.IsPropertyAnimated(component, property))
                return true;
            foreach (char channel in channels)
                if (AnimationMode.IsPropertyAnimated(component, property + "." + channel))
                    return true;
            return false;
        }

        private static void RecordDerivedChange(Component component)
        {
            // These values follow the SO. Keeping them out of the Undo stack lets undoing the
            // source assignment/property restore its preview instead of adding a second undo step.
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
        }
    }
}
