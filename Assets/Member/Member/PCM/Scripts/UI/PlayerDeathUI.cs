using DG.Tweening;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using GDH;
using GGMLib.EventSystem;
using KYM.ScreenFeedbackSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using JJK.Progress;
using JJK.SceneLoad;

namespace PCM.UI
{
    public sealed class PlayerDeathUI : MonoBehaviour
    {
        private static readonly Color32 Ink = new Color32(20, 20, 20, 255);

        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private CameraShakeSettings _deathShake = new CameraShakeSettings
        {
            Duration = 1.1f,
            PositionAmplitude = new Vector2(1.35f, 1.1f),
            RotationAmplitude = 7f,
            Frequency = 25f,
            UseUnscaledTime = true
        };
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Range(.5f, .95f)] private float titleWidth = .90f;
        [SerializeField, Range(.55f, 1f)] private float titleCondensation = .84f;
        [SerializeField, Range(0f, 1f)] private float backgroundAlpha = .65f;
        [SerializeField, Min(.01f)] private float dimDuration = .10f;
        [SerializeField, Min(0f)] private float titleStart = .12f;
        [SerializeField, Min(.01f)] private float titleSettleDuration = .07f;
        [SerializeField, Min(1f)] private float titleImpactScale = 1.18f;
        [SerializeField, Min(0f)] private float titleEnd = 1.15f;
        [SerializeField, Min(0f)] private float resultStart = 1.23f;
        [SerializeField, Min(.01f)] private float resultDuration = .14f;
        [SerializeField, Range(.5f, 1f)] private float resultStartScale = .94f;
        [SerializeField, Min(0f)] private float progressStart = 1.45f;
        [SerializeField, Min(.01f)] private float progressDuration = .55f;
        [SerializeField, Min(0f)] private float resultActionsStart = 2f;
        [SerializeField] private RectTransform resultActions;
        [SerializeField] private UnityEvent onTitle = new UnityEvent();
        [SerializeField] private UnityEvent onRetry = new UnityEvent();
        [SerializeField, Range(0f, 1f)] private float previewProgress = .475f;

        private RuntimeUI hud;
        private HealthModule source;
        [SerializeField] private RectTransform titleArea;
        [SerializeField] private TextMeshProUGUI deathTitle;
        [SerializeField] private Text pixelDeathTitle;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private CanvasGroup results;
        [SerializeField] private Image dim;
        [SerializeField] private RectTransform progressPanel;
        [SerializeField] private RectTransform phaseMarkers;
        [SerializeField] private RectTransform progressMarker;
        [SerializeField] private RectTransform[] segmentFills;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private TextMeshProUGUI percentLabel;
        [SerializeField] private CanvasGroup actionGroup;
        private Coroutine animationRoutine;
        private bool shown;
        private bool loadingScene;
        public bool IsShowing => shown;

        private void Awake()
        {
            hud = GetComponentInParent<RuntimeUI>();
            if (!dim || !titleArea || !results || !actionGroup || segmentFills == null)
            {
                Debug.LogError("Assign the Death UI Canvas references on the HUD prefab.", this);
                enabled = false;
                return;
            }
            if (titleButton) titleButton.onClick.AddListener(GoToTitle);
            if (retryButton) retryButton.onClick.AddListener(RetryBattle);
            Hide();
        }

        private void Start()
        {
            if (source && source.IsDead) Play();
        }

        public void GoToTitle()
        {
            string titleScene = StageProgress.IsBossScene(gameObject.scene.path)
                ? StageProgress.TitleScene
                : hud && hud.menuView ? hud.menuView.TitleScene : "Title";
            RunResultAction(onTitle, titleScene);
        }

        public void RetryBattle()
        {
            RunResultAction(onRetry, gameObject.scene.path);
        }

        private void RunResultAction(UnityEvent customAction, string scene)
        {
            if (loadingScene || previewing || !results || !results.interactable) return;
            if (customAction.GetPersistentEventCount() > 0)
            {
                customAction.Invoke();
                return;
            }

            if (string.IsNullOrWhiteSpace(scene) || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"The result screen could not load '{scene}'. Check the Build Profiles scene list.", this);
                return;
            }

            loadingScene = true;
            if (customAction == onRetry && StageProgress.IsBossScene(scene))
            {
                foreach (var battle in FindObjectsByType<BossBattleFlow>(FindObjectsSortMode.None))
                    if (battle.gameObject.scene == gameObject.scene)
                    {
                        battle.RestoreStartingWords();
                        break;
                    }
            }
            SetActionsEnabled(false);
            Time.timeScale = 1f;
            SceneLoader.Load(scene);
        }

        private static RectTransform Child(string childName, Transform parent, Vector2 min, Vector2 max)
        {
            var child = new GameObject(childName, typeof(RectTransform));
            child.layer = parent.gameObject.layer;
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private TextMeshProUGUI MakeText(Transform parent, string value, Vector2 min, Vector2 max, int size)
        {
            var text = Child(value.Length > 0 ? value : "Result", parent, min, max)
                .gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset labelFont = hud && hud.ResultFont ? hud.ResultFont : font;
            if (labelFont) text.font = labelFont;
            text.text = value;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ink;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = size;
            text.raycastTarget = false;
            return text;
        }

        private void LayoutTitle()
        {
            Rect canvas = ((RectTransform)transform).rect;
            if (canvas.width <= 0f || canvas.height <= 0f) return;

            if (pixelDeathTitle)
            {
                pixelDeathTitle.fontSize = 100;
                Vector2 natural = InGameTitleStyle.Measure(pixelDeathTitle);
                float horizontalFit = canvas.width * titleWidth / Mathf.Max(1f, natural.x * titleCondensation);
                float verticalFit = canvas.height * .74f / Mathf.Max(1f, natural.y * titleImpactScale);
                pixelDeathTitle.fontSize = Mathf.Max(1, Mathf.FloorToInt(100f * Mathf.Min(horizontalFit, verticalFit)));
                pixelDeathTitle.rectTransform.localScale = new Vector3(titleCondensation, 1f, 1f);
                return;
            }

            RectTransform rect = deathTitle.rectTransform;
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(titleCondensation, 1f, 1f);
            deathTitle.fontSize = 100f;
            deathTitle.ForceMeshUpdate(true);
            Vector3 glyphSize = deathTitle.textBounds.size;
            if (glyphSize.x <= 0f || glyphSize.y <= 0f)
                glyphSize = deathTitle.GetPreferredValues(deathTitle.text);
            float widthScale = canvas.width * titleWidth / Mathf.Max(1f, glyphSize.x * titleCondensation);
            float heightScale = canvas.height * .74f / Mathf.Max(1f, glyphSize.y * titleImpactScale);
            deathTitle.fontSize = 100f * Mathf.Min(widthScale, heightScale);
            deathTitle.ForceMeshUpdate(true);
            Vector3 center = deathTitle.textBounds.center;
            rect.anchoredPosition = new Vector2(-center.x * titleCondensation, -center.y);
        }

        private void OnRectTransformDimensionsChange()
        {
            if ((deathTitle || pixelDeathTitle) && titleArea.gameObject.activeInHierarchy) LayoutTitle();
        }

        public void Bind(HealthModule health)
        {
            if (source == health) return;
            if (source)
            {
                source.OnDeath -= Play;
                source.OnHealthChanged -= HandleHealthChanged;
            }

            source = health;
            if (!source) return;
            source.OnDeath += Play;
            source.OnHealthChanged += HandleHealthChanged;
            if (source.IsDead) Play();
            else if (dim) Hide();
        }

        private void HandleHealthChanged(float current, float maximum)
        {
            if (current <= 0f && source && source.IsDead)
            {
                if (!shown || previewing) Play();
            }
            else if (shown && current > 0f)
            {
                Hide();
            }
        }

        [ContextMenu("Preview Death UI")]
        public void Preview()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || !dim) return;
            Hide();
            PlaySequence(true);
        }

        [ContextMenu("Close Death UI Preview")]
        private void ClosePreview()
        {
            if (previewing) Hide();
        }

        private bool previewing;
        internal void ShowDeath() => Play();

        private void Play()
        {
            if (previewing) Hide();
            PlaySequence(false);
        }

        private void PlaySequence(bool preview)
        {
            if (shown || !isActiveAndEnabled || !dim) return;
            shown = true;
            previewing = preview;
            if (_screenFeedbackChannel != null)
            {
                _screenFeedbackChannel.RaiseEvent(new ResultHitStopRequestedEvent());
                _screenFeedbackChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _deathShake));
            }


            var boss = BossHudModule.Current;
            BossProgressSnapshot snapshot = default;
            bool hasProgress = boss && boss.TryCaptureProgress(out snapshot);
            if (preview)
            {
                snapshot = new BossProgressSnapshot(hasProgress ? snapshot.BossName : "보스",
                    previewProgress, boss ? boss.CopyValidPhaseBoundaries() : System.Array.Empty<float>(), true);
                hasProgress = true;
            }
            progressPanel.gameObject.SetActive(hasProgress);
            if (hasProgress) PrepareBossProgress(snapshot);

            animationRoutine = StartCoroutine(AnimateDeath(hasProgress, snapshot.Progress));
        }

        private IEnumerator AnimateDeath(bool hasProgress, float target)
        {
            float hideTitleAt = Mathf.Max(titleEnd, titleStart + titleSettleDuration);
            float showResultAt = Mathf.Max(resultStart, hideTitleAt);
            float moveProgressAt = Mathf.Max(progressStart, showResultAt + resultDuration);
            float unlockAt = Mathf.Max(HitStopManager.ResultDuration, resultActionsStart, moveProgressAt + progressDuration);
            dim.gameObject.SetActive(true);

            // Cap each step so an editor menu or a long frame cannot skip the title.
            float elapsed = 0f;
            while (elapsed < unlockAt)
            {
                yield return null;
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                dim.color = new Color(0f, 0f, 0f, DOVirtual.EasedValue(0f, backgroundAlpha,
                    Fraction(elapsed, dimDuration), Ease.OutQuad));

                bool titleVisible = elapsed >= titleStart && elapsed < hideTitleAt;
                if (titleVisible != titleArea.gameObject.activeSelf)
                {
                    titleArea.gameObject.SetActive(titleVisible);
                    if (titleVisible)
                    {
                        Canvas.ForceUpdateCanvases();
                        LayoutTitle();
                    }
                }

                if (titleVisible)
                {
                    float impact = Fraction(elapsed - titleStart, titleSettleDuration);
                    titleArea.localScale = Vector3.one * DOVirtual.EasedValue(titleImpactScale, 1f, impact, Ease.OutCubic);
                }

                if (elapsed >= showResultAt)
                {
                    if (!results.gameObject.activeSelf) results.gameObject.SetActive(true);
                    float appearance = Fraction(elapsed - showResultAt, resultDuration);
                    float eased = DOVirtual.EasedValue(0f, 1f, appearance, Ease.OutCubic);
                    results.alpha = eased;
                    results.transform.localScale = Vector3.one * Mathf.Lerp(resultStartScale, 1f, eased);
                }

                if (hasProgress && elapsed >= moveProgressAt)
                    SetProgress(DOVirtual.EasedValue(0f, target,
                        Fraction(elapsed - moveProgressAt, progressDuration), Ease.OutCubic));
            }

            if (hasProgress) SetProgress(target);
            if (!previewing && EventSystem.current &&
                EventSystem.current.currentInputModule is InputSystemUIInputModule uiInput &&
                (uiInput.point?.action == null || uiInput.leftClick?.action == null))
            {
                uiInput.AssignDefaultActions();
            }
            SetActionsEnabled(!previewing);
            if (!previewing && retryButton && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
            animationRoutine = null;
        }

        private static float Fraction(float elapsed, float duration) => Mathf.Clamp01(elapsed / Mathf.Max(.001f, duration));

        private void PrepareBossProgress(BossProgressSnapshot snapshot)
        {
            string metric = snapshot.HasPhaseProgress ? "보스 진행도" : "보스 체력 감소";
            progressLabel.text = string.IsNullOrWhiteSpace(snapshot.BossName) ? metric : $"{snapshot.BossName}   /   {metric}";

            for (int index = phaseMarkers.childCount - 1; index >= 0; index--)
            {
                var oldMarker = phaseMarkers.GetChild(index).gameObject;
                oldMarker.SetActive(false);
                Destroy(oldMarker);
            }

            AddPhaseMarker("시작", 0f, TextAlignmentOptions.MidlineLeft);
            for (int index = 0; index < snapshot.Boundaries.Count; index++)
                AddPhaseMarker($"{index + 2}단계", snapshot.Boundaries[index], TextAlignmentOptions.Center);
            AddPhaseMarker("클리어", 1f, TextAlignmentOptions.MidlineRight);
            SetProgress(0f);
        }

        private void AddPhaseMarker(string value, float position, TextAlignmentOptions alignment)
        {
            var marker = Child("Phase Tick", phaseMarkers, new Vector2(position, .20f), new Vector2(position, .42f));
            marker.sizeDelta = new Vector2(2f, 0f);
            AddImage(marker, Ink);

            var label = MakeText(phaseMarkers, value, new Vector2(position, 0f), new Vector2(position, .18f), 24);
            label.alignment = alignment;
            label.color = new Color32(85, 85, 85, 255);
            var rect = label.rectTransform;
            float pivot = alignment == TextAlignmentOptions.MidlineLeft ? 0f :
                alignment == TextAlignmentOptions.MidlineRight ? 1f : .5f;
            rect.pivot = new Vector2(pivot, .5f);
            rect.sizeDelta = new Vector2(115f, 0f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void SetProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            float filledSegments = progress * segmentFills.Length;
            for (int index = 0; index < segmentFills.Length; index++)
            {
                var fill = segmentFills[index];
                float fraction = Mathf.Clamp01(filledSegments - index);
                if (fill.anchorMax.x != fraction) fill.anchorMax = new Vector2(fraction, 1f);
            }
            progressMarker.anchorMin = new Vector2(progress, .37f);
            progressMarker.anchorMax = new Vector2(progress, .37f);
            percentLabel.SetText("{0:1}%", progress * 100f);
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void SetActionsEnabled(bool enabled)
        {
            results.interactable = enabled;
            results.blocksRaycasts = enabled;
            if (!actionGroup) return;
            actionGroup.interactable = enabled;
            actionGroup.blocksRaycasts = enabled;
        }

        private void Hide()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null;
            if (shown && _screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
            shown = false;
            loadingScene = false;
            previewing = false;
            dim.color = Color.clear;
            titleArea.localScale = Vector3.one;
            results.alpha = 0f;
            SetActionsEnabled(false);
            dim.gameObject.SetActive(false);
            titleArea.gameObject.SetActive(false);
            results.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            Bind(null);
            if (dim) Hide();
        }
    }
}

