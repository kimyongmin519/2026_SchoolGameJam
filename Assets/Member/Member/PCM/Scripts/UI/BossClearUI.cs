using DG.Tweening;
using GDH;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class BossClearUI : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Min(.01f)] private float revealDuration = .18f;
        [SerializeField, Min(0f)] private float holdDuration = .67f;
        [SerializeField, Min(.01f)] private float exitDuration = .08f;
        [SerializeField, Range(0f, 1f)] private float backgroundAlpha = .45f;
        [SerializeField, Range(.9f, .95f)] private float screenWidth = .93f;
        [SerializeField] private float rotationZ = 17f;
        [SerializeField] private Ease revealEase = Ease.OutQuad;
        [SerializeField] private Ease exitEase = Ease.InExpo;

        private RectTransform dim;
        private RectTransform rotated;
        private RectTransform wipeMask;
        private TextMeshProUGUI clearText;
        private CanvasGroup group;
        private TMP_FontAsset runtimeFont;
        private HealthModule source;
        private Sequence sequence;
        private float reveal;
        private float maskWidth;
        public int DefeatedBossCount { get; private set; }

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 120;

            group = gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            dim = RectChild("DimBackground", transform, Vector2.zero, Vector2.one);
            var background = dim.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, backgroundAlpha);
            background.raycastTarget = false;

            var center = Vector2.one * .5f;
            rotated = RectChild("RotatedContainer", transform, center, center);
            rotated.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            wipeMask = RectChild("RevealMask", rotated, center, center);
            wipeMask.pivot = new Vector2(0f, .5f);
            var maskGraphic = wipeMask.gameObject.AddComponent<Image>();
            maskGraphic.raycastTarget = false;
            wipeMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var label = RectChild("ClearText", wipeMask, new Vector2(0f, .5f), new Vector2(0f, .5f));
            label.pivot = new Vector2(0f, .5f);
            clearText = label.gameObject.AddComponent<TextMeshProUGUI>();
            if (!font)
            {
                runtimeFont = TMP_FontAsset.CreateFontAsset(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
                runtimeFont.hideFlags = HideFlags.DontSave;
            }
            clearText.font = font ? font : runtimeFont;
            clearText.fontStyle = FontStyles.Bold;
            clearText.alignment = TextAlignmentOptions.Center;
            clearText.textWrappingMode = TextWrappingModes.NoWrap;
            clearText.raycastTarget = false;
            clearText.color = new Color32(245, 245, 245, 255);
            clearText.text = "CLEARED!";
            Hide();
        }

        private static RectTransform RectChild(string objectName, Transform parent, Vector2 min, Vector2 max)
        {
            var child = new GameObject(objectName, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void OnEnable()
        {
            BossHudModule.Changed += Bind;
            Bind(BossHudModule.Current);
        }

        private void OnDisable()
        {
            BossHudModule.Changed -= Bind;
            Bind(null);
            sequence?.Kill();
            sequence = null;
            if (dim) Hide();
        }

        private void Bind(BossHudModule module)
        {
            if (source) source.OnDeath -= HandleBossDeath;
            source = module ? module.Health : null;
            if (source) source.OnDeath += HandleBossDeath;
        }

        private void HandleBossDeath()
        {
            DefeatedBossCount++;
            Play();
        }

        private void Update()
        {
            if (Debug.isDebugBuild && Keyboard.current?.f9Key.wasPressedThisFrame == true)
                Play();
        }

        [ContextMenu("Preview Clear")]
        public void Play()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || sequence != null || !clearText) return;

            dim.gameObject.SetActive(true);
            rotated.gameObject.SetActive(true);
            group.alpha = 1f;
            Canvas.ForceUpdateCanvases();
            LayoutText();
            SetReveal(0f);

            sequence = DOTween.Sequence()
                .Append(DOVirtual.Float(0f, 1f, revealDuration, SetReveal).SetEase(revealEase))
                .AppendInterval(holdDuration)
                .Append(group.DOFade(0f, exitDuration).SetEase(exitEase))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    sequence = null;
                    Hide();
                });
        }

        private void OnRectTransformDimensionsChange()
        {
            if (sequence != null && clearText) LayoutText();
        }

        private void LayoutText()
        {
            Rect canvas = ((RectTransform)transform).rect;
            clearText.fontSize = 100f;
            Vector2 natural = clearText.GetPreferredValues("CLEARED!");
            float radians = rotationZ * Mathf.Deg2Rad;
            float cosine = Mathf.Abs(Mathf.Cos(radians));
            float sine = Mathf.Abs(Mathf.Sin(radians));
            float projectedWidth = natural.x * cosine + natural.y * sine;
            float projectedHeight = natural.x * sine + natural.y * cosine;
            float scale = Mathf.Min(canvas.width * screenWidth / Mathf.Max(1f, projectedWidth),
                canvas.height * .88f / Mathf.Max(1f, projectedHeight));
            clearText.fontSize = 100f * scale;
            float padding = 2f * scale;
            Vector2 size = natural * scale + Vector2.one * padding * 2f;
            maskWidth = size.x;
            wipeMask.sizeDelta = size;
            wipeMask.anchoredPosition = new Vector2(-maskWidth * .5f, 0f);
            clearText.rectTransform.sizeDelta = size;
            clearText.rectTransform.anchoredPosition = Vector2.zero;
            SetReveal(reveal);
        }

        private void SetReveal(float value)
        {
            reveal = value;
            clearText.enabled = value > 0f;
            wipeMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, maskWidth * value);
        }

        private void Hide()
        {
            SetReveal(0f);
            group.alpha = 0f;
            dim.gameObject.SetActive(false);
            rotated.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (runtimeFont) Destroy(runtimeFont);
        }
    }
}
