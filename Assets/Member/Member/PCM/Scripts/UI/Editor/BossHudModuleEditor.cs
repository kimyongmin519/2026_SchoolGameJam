using UnityEditor;
using UnityEngine;

namespace PCM.UI.Editor
{
    [CustomEditor(typeof(BossHudModule))]
    public sealed class BossHudModuleEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var module = (BossHudModule)target;

            if (!module.HasValidPhaseBoundaries())
            {
                EditorGUILayout.HelpBox(
                    "Use unique boundary values greater than 0 and less than 1, in ascending order.",
                    MessageType.Warning);
            }

            EditorGUILayout.LabelField("Phase Bar Preview", EditorStyles.boldLabel);
            Rect track = EditorGUILayout.GetControlRect(false, 24f);
            if (Event.current.type != EventType.Repaint) return;

            EditorGUI.DrawRect(track, new Color32(236, 236, 236, 255));
            float[] boundaries = module.CopyValidPhaseBoundaries();
            float start = track.xMin;
            for (int index = 0; index <= boundaries.Length; index++)
            {
                bool hasBoundary = index < boundaries.Length;
                float end = hasBoundary ? track.xMin + track.width * boundaries[index] : track.xMax;
                float width = end - start;
                if (width >= 20f)
                {
                    var label = new GUIStyle(EditorStyles.centeredGreyMiniLabel);
                    label.normal.textColor = new Color32(20, 20, 20, 255);
                    GUI.Label(new Rect(start, track.y, width, track.height), $"P{index + 1}", label);
                }

                if (hasBoundary)
                    EditorGUI.DrawRect(new Rect(end - 1f, track.y, 2f, track.height), Color.black);
                start = end;
            }
        }
    }
}
