using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class InGameTitleStyle : ScriptableObject
    {
        [SerializeField] private Font emphasisFont;
        [SerializeField] private Texture2D bandTexture;
        [SerializeField] private Color startColor = new Color(.2f, .5f, .16f);
        [SerializeField] private Color settingsColor = new Color(.13333334f, .47058824f, .74509805f);
        [SerializeField, Min(.1f)] private float dotSize = 4f;
        [SerializeField] private float scrollSpeed = 40f;
        [SerializeField] private Vector2 shadowOffset = new Vector2(0f, -12f);
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, .6f);

        public Font EmphasisFont => emphasisFont;
        public Color StartColor => startColor;
        public Color SettingsColor => settingsColor;
        public Vector2 ShadowOffset => shadowOffset;

        public Text AddEmphasis(RectTransform rect, string value, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool shadow = false)
        {
            var label = rect.gameObject.AddComponent<Text>();
            ApplyEmphasis(label);
            label.text = value;
            label.color = color;
            label.fontSize = size;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var effect = label.gameObject.AddComponent<Shadow>();
                effect.effectDistance = shadowOffset;
                effect.effectColor = shadowColor;
            }
            return label;
        }

        public void ApplyEmphasis(Text label)
        {
            label.font = emphasisFont;
            label.fontStyle = FontStyle.Normal;
            label.alignByGeometry = true;
        }

        internal static Vector2 Measure(Text label)
        {
            var settings = label.GetGenerationSettings(new Vector2(4096f, 2048f));
            var generator = label.cachedTextGeneratorForLayout;
            return new Vector2(generator.GetPreferredWidth(label.text, settings),
                generator.GetPreferredHeight(label.text, settings)) / label.pixelsPerUnit;
        }

        public RawImage AddBand(RectTransform rect, Color color, Button selection = null, bool alwaysShow = false)
        {
            if (!bandTexture) return null;
            var band = rect.gameObject.AddComponent<RawImage>();
            band.texture = bandTexture;
            band.color = color;
            band.raycastTarget = false;
            var motion = (selection ? selection.gameObject : rect.gameObject).AddComponent<TitleBandMotion>();
            motion.Configure(band, dotSize, scrollSpeed, selection, alwaysShow);
            return band;
        }

        public void StyleButton(Button button, Color color, bool alwaysShow = false)
        {
            if (!button || !bandTexture) return;
            var textureLayer = new GameObject("Title Band", typeof(RectTransform));
            var rect = (RectTransform)textureLayer.transform;
            rect.SetParent(button.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(3f, 3f);
            rect.offsetMax = new Vector2(-3f, -3f);
            AddBand(rect, color, button, alwaysShow);
            if (button.TryGetComponent<MenuFeedback>(out var feedback)) feedback.UseTitleBand(alwaysShow);
        }
    }
}
