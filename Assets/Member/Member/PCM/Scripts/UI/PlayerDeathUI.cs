using DG.Tweening;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using GDH;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace PCM.UI
{
    public sealed class PlayerDeathUI : MonoBehaviour
    {
        private static readonly Color32 Ink = new Color32(20, 20, 20, 255);
        private static readonly Color32 Paper = new Color32(236, 236, 236, 255);
        private static readonly Color32 White = new Color32(245, 245, 245, 255);

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private TMP_FontAsset titleFont;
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
        [SerializeField, Range(4, 48)] private int segmentCount = 36;
        [SerializeField, Min(1f)] private float cornerStep = 3f;
        [SerializeField, Range(0f, 1f)] private float previewProgress = .475f;

        private RuntimeUI hud;
        private BossClearUI bossClear;
        private HealthModule source;
        private RectTransform titleArea;
        private TextMeshProUGUI deathTitle;
        private CanvasGroup results;
        private Image dim;
        private TextMeshProUGUI timeLabel;
        private TextMeshProUGUI bossesLabel;
        private RectTransform progressPanel;
        private RectTransform phaseMarkers;
        private RectTransform progressMarker;
        private RectTransform[] segmentFills;
        private TextMeshProUGUI progressLabel;
        private TextMeshProUGUI percentLabel;
        private CanvasGroup actionGroup;
        private Coroutine animationRoutine;
        private bool shown;
        private bool loadingScene;
        public bool IsShowing => shown;

        private void Awake()
        {
            hud = GetComponentInParent<RuntimeUI>();
            if (hud) bossClear = hud.GetComponentInChildren<BossClearUI>(true);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 130;

            dim = AddImage(Child("Dim Background", transform, Vector2.zero, Vector2.one), Color.clear);
            titleArea = Child("Death Title", transform, Vector2.zero, Vector2.one);
            deathTitle = MakeText(titleArea, "YOU DIED!", Vector2.zero, Vector2.one, 120);
            if (titleFont) deathTitle.font = titleFont;
            deathTitle.color = White;
            deathTitle.enableAutoSizing = false;
            deathTitle.overflowMode = TextOverflowModes.Overflow;

            var area = Child("Run Results", transform, new Vector2(.09f, .11f), new Vector2(.91f, .89f));
            results = area.gameObject.AddComponent<CanvasGroup>();
            AddImage(area, Paper);
            area.gameObject.AddComponent<PixelPanelEffect>().ConfigureAllCorners(cornerStep, 2f);

            var resultHeader = Child("Header", area, new Vector2(0f, .83f), Vector2.one);
            AddImage(resultHeader, Ink);
            resultHeader.gameObject.AddComponent<PixelPanelEffect>().ConfigureTopCorners(cornerStep);
            var resultTitle = MakeText(resultHeader, "DEFEATED", new Vector2(.06f, 0f), new Vector2(.57f, 1f), 60);
            resultTitle.alignment = TextAlignmentOptions.MidlineLeft;
            resultTitle.color = White;
            var resultCaption = MakeText(resultHeader, "BATTLE RESULT", new Vector2(.57f, 0f), new Vector2(.94f, 1f), 30);
            resultCaption.alignment = TextAlignmentOptions.MidlineRight;
            resultCaption.color = new Color32(185, 185, 185, 255);

            timeLabel = MakeText(area, "", new Vector2(.06f, .23f), new Vector2(.49f, .30f), 22);
            bossesLabel = MakeText(area, "", new Vector2(.51f, .23f), new Vector2(.94f, .30f), 22);
            timeLabel.alignment = TextAlignmentOptions.MidlineLeft;
            bossesLabel.alignment = TextAlignmentOptions.MidlineRight;
            timeLabel.color = bossesLabel.color = new Color32(102, 102, 102, 255);
            var divider = Child("Divider", area, new Vector2(.06f, .21f), new Vector2(.94f, .21f));
            divider.sizeDelta = new Vector2(0f, 2f);
            AddImage(divider, Ink);

            progressPanel = Child("Boss Progress", area, new Vector2(.06f, .30f), new Vector2(.94f, .81f));
            progressLabel = MakeText(progressPanel, "", new Vector2(0f, .65f), new Vector2(.74f, 1f), 38);
            progressLabel.alignment = TextAlignmentOptions.MidlineLeft;
            percentLabel = MakeText(progressPanel, "", new Vector2(.74f, .60f), Vector2.one, 100);
            percentLabel.alignment = TextAlignmentOptions.MidlineRight;
            var progressRule = Child("Progress Divider", progressPanel, new Vector2(0f, .59f), new Vector2(1f, .59f));
            progressRule.sizeDelta = new Vector2(0f, 2f);
            AddImage(progressRule, Ink);
            BuildProgressBar();

            if (!GetComponent<GraphicRaycaster>()) gameObject.AddComponent<GraphicRaycaster>();
            if (resultActions)
            {
                resultActions.SetParent(area, false);
                resultActions.anchorMin = new Vector2(.06f, .05f);
                resultActions.anchorMax = new Vector2(.94f, .17f);
                resultActions.offsetMin = resultActions.offsetMax = Vector2.zero;
            }
            else
            {
                resultActions = Child("Result Actions", area, new Vector2(.06f, .05f), new Vector2(.94f, .17f));
                BuildResultButton("TITLE", resultActions, 0f, .31f, false, GoToTitle);
                BuildResultButton("RETRY", resultActions, .35f, 1f, true, RetryBattle);
            }
            actionGroup = resultActions.GetComponent<CanvasGroup>();
            if (!actionGroup) actionGroup = resultActions.gameObject.AddComponent<CanvasGroup>();
            Hide();
        }

        private void Start()
        {
            if (source && source.IsDead) Play();
        }

        private void BuildResultButton(string label, Transform parent, float from, float to, bool primary, UnityAction click)
        {
            var rect = Child(label, parent, new Vector2(from, 0f), new Vector2(to, 1f));
            var background = AddImage(rect, primary ? Ink : Color.white);
            background.raycastTarget = true;
            rect.gameObject.AddComponent<PixelPanelEffect>().ConfigureAllCorners(cornerStep, 2f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(click);
            var colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;

            var text = MakeText(rect, label, Vector2.zero, Vector2.one, 40);
            text.color = primary ? White : Ink;
            if (primary)
            {
                var icon = Child("Play Icon", rect, new Vector2(.34f, .5f), new Vector2(.34f, .5f));
                icon.sizeDelta = new Vector2(18f, 18f);
                for (int index = 0; index < 6; index++)
                {
                    float inset = index / 12f;
                    float left = index / 6f;
                    AddImage(Child("Play Step", icon, new Vector2(left, inset),
                        new Vector2(left + 1f / 6f, 1f - inset)), White);
                }
            }
        }

        public void GoToTitle()
        {
            string titleScene = hud && hud.menuView ? hud.menuView.TitleScene : "Title";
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
            SetActionsEnabled(false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }

        private void BuildProgressBar()
        {
            var track = Child("Track", progressPanel, new Vector2(0f, .25f), new Vector2(1f, .36f));
            segmentFills = new RectTransform[segmentCount];
            for (int index = 0; index < segmentFills.Length; index++)
            {
                float start = (float)index / segmentFills.Length;
                float end = (float)(index + 1) / segmentFills.Length;
                var segment = Child("Segment", track, new Vector2(start, 0f), new Vector2(end, 1f));
                segment.offsetMin = new Vector2(1f, 0f);
                segment.offsetMax = new Vector2(-1f, 0f);
                AddImage(segment, new Color32(185, 185, 185, 255));
                segmentFills[index] = Child("Fill", segment, Vector2.zero, new Vector2(0f, 1f));
                AddImage(segmentFills[index], Ink);
            }

            phaseMarkers = Child("Phase Markers", progressPanel, Vector2.zero, Vector2.one);
            progressMarker = Child("Reached Position", progressPanel, new Vector2(0f, .37f), new Vector2(0f, .37f));
            progressMarker.sizeDelta = new Vector2(24f, 14f);
            progressMarker.pivot = new Vector2(.5f, 0f);
            for (int index = 0; index < 6; index++)
            {
                float inset = (5 - index) / 12f;
                float bottom = index / 6f;
                AddImage(Child("Pointer Step", progressMarker, new Vector2(inset, bottom),
                    new Vector2(1f - inset, bottom + 1f / 6f)), Ink);
            }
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
            if (font) text.font = font;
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
            if (deathTitle && titleArea.gameObject.activeInHierarchy) LayoutTitle();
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

            int seconds = hud ? hud.SurvivalSeconds : 0;
            timeLabel.text = $"TIME SURVIVED   {seconds / 60:00}:{seconds % 60:00}";
            bossesLabel.text = $"BOSSES DEFEATED   {(bossClear ? bossClear.DefeatedBossCount : 0)}";

            var boss = BossHudModule.Current;
            BossProgressSnapshot snapshot = default;
            bool hasProgress = boss && boss.TryCaptureProgress(out snapshot);
            if (preview)
            {
                snapshot = new BossProgressSnapshot(hasProgress ? snapshot.BossName : "BOSS",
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
            float unlockAt = Mathf.Max(resultActionsStart, moveProgressAt + progressDuration);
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
            animationRoutine = null;
        }

        private static float Fraction(float elapsed, float duration) => Mathf.Clamp01(elapsed / Mathf.Max(.001f, duration));

        private void PrepareBossProgress(BossProgressSnapshot snapshot)
        {
            string metric = snapshot.HasPhaseProgress ? "BOSS PROGRESS" : "BOSS HP LOST";
            progressLabel.text = string.IsNullOrWhiteSpace(snapshot.BossName) ? metric : $"{snapshot.BossName}   /   {metric}";

            for (int index = phaseMarkers.childCount - 1; index >= 0; index--)
            {
                var oldMarker = phaseMarkers.GetChild(index).gameObject;
                oldMarker.SetActive(false);
                Destroy(oldMarker);
            }

            AddPhaseMarker("START", 0f, TextAlignmentOptions.MidlineLeft);
            for (int index = 0; index < snapshot.Boundaries.Count; index++)
                AddPhaseMarker($"PHASE {index + 2}", snapshot.Boundaries[index], TextAlignmentOptions.Center);
            AddPhaseMarker("CLEAR", 1f, TextAlignmentOptions.MidlineRight);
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

