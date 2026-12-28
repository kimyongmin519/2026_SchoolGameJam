using UnityEditor;
using UnityEngine;

namespace KYM.CombatSystem.Editor
{
    [CustomEditor(typeof(Weapon), true)]
    public class WeaponEditor : UnityEditor.Editor
    {
        private WeaponDataSO _previewTarget;

        private void OnEnable()
        {
            WeaponEditPreview.ScheduleRefresh();
            _previewTarget = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(
                "Assets/Member/Member/KYM/03.GameAssets/Weapons/Hammer.asset");
            if (Application.isPlaying)
                ((Weapon)target).Prewarm(_previewTarget);
        }

        public override void OnInspectorGUI()
        {
            if (DrawDefaultInspector())
                WeaponEditPreview.ScheduleRefresh();
            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            _previewTarget = (WeaponDataSO)EditorGUILayout.ObjectField(
                "Preview Target", _previewTarget, typeof(WeaponDataSO), false);
            if (EditorGUI.EndChangeCheck() && Application.isPlaying)
                ((Weapon)target).Prewarm(_previewTarget);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || _previewTarget == null))
            {
                if (GUILayout.Button("Change Weapon (Play Mode)"))
                    ((Weapon)target).ChangeWeapon(_previewTarget);
            }
        }

        [MenuItem("GameObject/KYM/Weapon", false, 10)]
        private static void CreateWeapon(MenuCommand command)
        {
            var weapon = new GameObject("Weapon", typeof(SpriteRenderer), typeof(Weapon));
            GameObjectUtility.SetParentAndAlign(weapon, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(weapon, "Create Weapon");
            Selection.activeGameObject = weapon;
        }

        [MenuItem("GameObject/KYM/Melee Weapon", false, 11)]
        private static void CreateMeleeWeapon(MenuCommand command)
        {
            var weapon = new GameObject("Melee Weapon", typeof(SpriteRenderer), typeof(MeleeWeapon));
            GameObjectUtility.SetParentAndAlign(weapon, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(weapon, "Create Melee Weapon");
            Selection.activeGameObject = weapon;
        }
    }
}
