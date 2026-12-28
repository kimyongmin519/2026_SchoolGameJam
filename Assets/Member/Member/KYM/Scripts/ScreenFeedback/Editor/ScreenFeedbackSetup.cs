using GGMLib.EventSystem;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem.Editor
{
    public static class ScreenFeedbackSetup
    {
        public const string ChannelPath = "Assets/Member/Member/KYM/03.GameAssets/ScreenFeedback/ScreenFeedbackChannel.asset";

        [MenuItem("Tools/KYM/Screen Feedback/Setup Selected Cinemachine Camera")]
        public static void SetupSelectedCamera()
        {
            GameObject selected = Selection.activeGameObject;
            if (selected == null || !selected.TryGetComponent(out CinemachineCamera camera))
            {
                Debug.LogWarning("Select a CinemachineCamera (for example FollowCam) first.");
                return;
            }

            GameEventChannelSO channel = AssetDatabase.LoadAssetAtPath<GameEventChannelSO>(ChannelPath);
            if (channel == null)
            {
                Debug.LogError("ScreenFeedbackChannel.asset is missing.");
                return;
            }

            CameraShakeManager manager = camera.GetComponent<CameraShakeManager>();
            if (manager == null)
                manager = Undo.AddComponent<CameraShakeManager>(camera.gameObject);

            var serialized = new SerializedObject(manager);
            serialized.FindProperty("_screenFeedbackChannel").objectReferenceValue = channel;
            serialized.ApplyModifiedProperties();
            Selection.activeObject = manager;
        }
    }
}
