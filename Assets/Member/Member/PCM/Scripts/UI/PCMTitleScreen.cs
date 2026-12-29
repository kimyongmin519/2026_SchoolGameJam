using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class PCMTitleScreen : MonoBehaviour
    {
        private const string BattleScene = "Assets/Member/Member/PCM/Scene/PCM Scene.unity";
        [SerializeField] private Font font;
        private bool loading;

        private void Awake()
        {
            PauseMenu.ClearBoardSnapshot();

            var cameraObject = new GameObject("Background Camera", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(20, 20, 20, 255);
            camera.cullingMask = 0;

            var screen = CreateControl("Title Canvas", transform, Vector2.zero, Vector2.one);
            var canvas = screen.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = screen.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960f, 540f);
            scaler.matchWidthOrHeight = .5f;
            screen.gameObject.AddComponent<GraphicRaycaster>();

            var backdrop = CreateControl("Background", screen, Vector2.zero, Vector2.one);
            var background = backdrop.gameObject.AddComponent<Image>();
            background.color = new Color32(20, 20, 20, 255);
            background.raycastTarget = false;

            var header = CreateControl("Title", screen, new Vector2(.15f, .53f), new Vector2(.85f, .75f));
            AddText(header, "타이틀", 65, new Color32(245, 245, 245, 255));

            var start = CreateControl("Start Button", screen, new Vector2(.36f, .35f), new Vector2(.64f, .46f));
            var startImage = start.gameObject.AddComponent<Image>();
            startImage.color = new Color32(245, 245, 245, 255);
            start.gameObject.AddComponent<PixelPanelEffect>().ConfigureAllCorners(2f, 1f);
            var button = start.gameObject.AddComponent<Button>();
            button.targetGraphic = startImage;
            button.onClick.AddListener(StartBattle);
            AddText(CreateControl("Label", start, Vector2.zero, Vector2.one),
                "시작", 26, new Color32(20, 20, 20, 255));

            if (!EventSystem.current)
            {
                var input = new GameObject("Event System", typeof(EventSystem));
                input.transform.SetParent(transform, false);
                var module = input.AddComponent<InputSystemUIInputModule>();
                if (!module.actionsAsset) module.AssignDefaultActions();
            }
            EventSystem.current?.SetSelectedGameObject(start.gameObject);
        }

        private static RectTransform CreateControl(string label, Transform parent, Vector2 min, Vector2 max)
        {
            var control = new GameObject(label, typeof(RectTransform));
            var rect = (RectTransform)control.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void AddText(RectTransform rect, string label, int size, Color color)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = label;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
        }

        private void StartBattle()
        {
            if (loading) return;
            loading = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(BattleScene);
        }
    }
}
