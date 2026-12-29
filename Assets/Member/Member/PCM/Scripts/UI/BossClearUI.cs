using DG.Tweening;
using GDH;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using KYM.ScreenFeedbackSystem;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class BossClearUI : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float revealDuration = .18f;
        [SerializeField, Min(0f)] private float holdDuration = .67f;
        [SerializeField, Min(.01f)] private float exitDuration = .08f;
        [SerializeField, Range(.9f, .95f)] private float screenWidth = .93f;
        [SerializeField] private float rotationZ = 17f;
        [SerializeField] private Ease revealEase = Ease.OutQuad;
        [SerializeField] private Ease exitEase = Ease.InExpo;
        [SerializeField] private bool showTitleBand = true;
        [SerializeField, Min(.01f)] private float bandFadeDuration = .12f;
        [SerializeField, Range(1f, 2f)] private float bandHeight = 1.14f;

        [Header("Clear Feedback")]
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private GameEventChannelSO _soundChannel;
        [SerializeField] private SoundClipSO _clearSound;
        [SerializeField] private CameraShakeSettings _clearShake = new CameraShakeSettings
        {
            Duration = 1.1f,
            PositionAmplitude = new Vector2(1.35f, 1.1f),
            RotationAmplitude = 7f,
            Frequency = 25f,
            UseUnscaledTime = true
        };

        [SerializeField] private RectTransform dim;
        [SerializeField] private RectTransform rotated;
        [SerializeField] private RectTransform wipeMask;
        [SerializeField] private Graphic clearText;
        [SerializeField] private Text pixelText;
        [SerializeField] private TextMeshProUGUI tmpText;
        [SerializeField] private RawImage titleBand;
        private InGameTitleStyle style;
        [SerializeField] private CanvasGroup group;
        private HealthModule source;
        private Sequence sequence;
        private float reveal;
        private float maskWidth;
        public int DefeatedBossCount { get; private set; }
        public event System.Action PresentationFinished;

        private void Awake()
        {
            var hud = GetComponentInParent<RuntimeUI>();
            style = hud ? hud.TitleStyle : null;
            if (!dim || !rotated || !wipeMask || !clearText || !group)
            {
                Debug.LogError("Assign the Boss Clear UI Canvas references on the HUD prefab.", this);
                enabled = false;
                return;
            }
            rotated.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            Hide();
        }

        private void OnEnable()
        {
            BossHudModule.Changed += Bind;
            Bind(BossHudModule.Current);
        }

        private void OnDisable()
        {
            if (_screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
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

            if (titleBand) titleBand.gameObject.SetActive(showTitleBand);
            if (titleBand && showTitleBand) titleBand.color = new Color(style.StartColor.r, style.StartColor.g, style.StartColor.b, 0f);
            sequence = DOTween.Sequence()
                .Append(DOVirtual.Float(0f, 1f, revealDuration, SetReveal).SetEase(revealEase))
                .AppendInterval(Mathf.Max(holdDuration, HitStopManager.ResultDuration - revealDuration))
                .Append(group.DOFade(0f, exitDuration).SetEase(exitEase))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    sequence = null;
                    Hide();
                    PresentationFinished?.Invoke();
                });
            if (titleBand && showTitleBand)
                sequence.Insert(0f, titleBand.DOFade(style.StartColor.a,
                    Mathf.Min(bandFadeDuration, revealDuration)).SetEase(Ease.OutQuad));
            if (_screenFeedbackChannel != null)
            {
                _screenFeedbackChannel.RaiseEvent(new ResultHitStopRequestedEvent());
                _screenFeedbackChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _clearShake));
            }
            if (_soundChannel != null && _clearSound != null)
                _soundChannel.RaiseEvent(new PlaySoundEvent().Init(transform.position, _clearSound));
        }

        private void OnRectTransformDimensionsChange()
        {
            if (sequence != null && clearText) LayoutText();
        }

        private void LayoutText()
        {
            Rect canvas = ((RectTransform)transform).rect;
            Vector2 natural;
            if (pixelText)
            {
                pixelText.fontSize = 100;
                natural = InGameTitleStyle.Measure(pixelText);
            }
            else
            {
                tmpText.fontSize = 100f;
                natural = tmpText.GetPreferredValues(tmpText.text);
            }
            float radians = rotationZ * Mathf.Deg2Rad;
            float cosine = Mathf.Abs(Mathf.Cos(radians));
            float sine = Mathf.Abs(Mathf.Sin(radians));
            float projectedWidth = natural.x * cosine + natural.y * sine;
            float projectedHeight = natural.x * sine + natural.y * cosine;
            float scale = Mathf.Min(canvas.width * screenWidth / Mathf.Max(1f, projectedWidth),
                canvas.height * .88f / Mathf.Max(1f, projectedHeight));
            if (pixelText) pixelText.fontSize = Mathf.Max(1, Mathf.FloorToInt(100f * scale));
            else tmpText.fontSize = 100f * scale;
            float padding = Mathf.Max(2f * scale, pixelText ? style.ShadowOffset.magnitude + 2f : 0f);
            Vector2 size = natural * scale + Vector2.one * padding * 2f;
            maskWidth = size.x;
            wipeMask.sizeDelta = size;
            wipeMask.anchoredPosition = new Vector2(-maskWidth * .5f, 0f);
            clearText.rectTransform.sizeDelta = size;
            clearText.rectTransform.anchoredPosition = Vector2.zero;
            if (titleBand)
                titleBand.rectTransform.sizeDelta = new Vector2(canvas.width / Mathf.Max(.01f, cosine) +
                    size.y * sine * 2f, size.y * bandHeight);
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

    }
}

