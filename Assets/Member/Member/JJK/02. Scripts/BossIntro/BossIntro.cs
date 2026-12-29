using System;
using DG.Tweening;
using GGMLib.EventSystem;
using UnityEngine;
using PCM.UI;
using UnityEngine.UI;

namespace JJK.BossIntro
{
    // 띠가 작아지며 페이드인 → 이름과 그림이 오른쪽에서 튀어나옴 → 잠시 멈춤
    // → 왼쪽으로 튕기며 띠가 얇아짐 → 띠가 확 커지면서 오른쪽으로 페이드아웃
    public class BossIntro : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO effectChannel;

        [Header("UI")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image dim;
        [SerializeField] private RectTransform band;
        [SerializeField] private CanvasGroup bandGroup;
        [SerializeField] private Image bandImage;
        [SerializeField] private Image portrait;
        [SerializeField] private Text nameText;
        [SerializeField] private Shadow nameShadow;

        [Header("연출")]
        [SerializeField, Min(1f)] private float startScale = 2.5f;
        [SerializeField, Min(0.01f)] private float enterDuration = 0.5f;
        [Tooltip("이름과 그림이 오른쪽에서 튀어나오는 시간")]
        [SerializeField, Min(0.01f)] private float contentDuration = 0.45f;
        [SerializeField, Min(0f)] private float holdDuration = 1.2f;

        [Header("퇴장: 왼쪽으로 튕기기")]
        [SerializeField, Min(0.01f)] private float bounceDuration = 0.22f;
        [SerializeField, Min(0f)] private float bounceDistance = 260f;
        [SerializeField, Min(0f)] private float bounceHeight = 430f;

        [Header("퇴장: 오른쪽으로 사라지기")]
        [SerializeField, Min(0.01f)] private float exitDuration = 0.4f;
        [Tooltip("늘리면 띠의 왼쪽 끝이 보일 수 있으니 Band의 Width도 두 배만큼 같이 늘릴 것")]
        [SerializeField, Min(0f)] private float exitDistance = 1800f;
        [SerializeField, Min(0f)] private float exitHeight = 1400f;

        [Header("배경")]
        [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.6f;

        // 이름과 그림이 화면 오른쪽 밖에서 출발하는 거리
        private const float ContentStartOffset = 1800f;
        // 씬 시작이나 폰트 로딩으로 프레임이 느려도 등장 연출이 건너뛰어지지 않게 한 프레임 진행량을 제한
        private const float MaxStep = 1f / 30f;

        private Sequence _sequence;
        private float _elapsed;
        private float _bandHeight;
        private float _nameX;
        private float _portraitX;

        public bool IsPlaying => _sequence != null;
        public event Action Finished;

        public void Play() => Play(nameText.text, portrait.sprite, bandImage.color);

        public void Play(string bossName, Sprite bossPortrait, Color bandColor)
            => HandlePlay(new PlayBossIntroEvent(bossName, bossPortrait, bandColor));

        private void Awake()
        {
            canvas.enabled = false;
            _bandHeight = band.sizeDelta.y;
            _nameX = nameText.rectTransform.anchoredPosition.x;
            _portraitX = portrait.rectTransform.anchoredPosition.x;
        }

        private void OnEnable() => effectChannel.AddListener<PlayBossIntroEvent>(HandlePlay);

        private void OnDisable()
        {
            effectChannel.RemoveListener<PlayBossIntroEvent>(HandlePlay);
            Stop();
        }

        private void Update()
        {
            if (_sequence == null || PauseMenu.IsOpen) return;

            _elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _sequence.Goto(_elapsed);

            if (_elapsed >= _sequence.Duration())
            {
                Stop();
                Finished?.Invoke();
            }
        }

        public void Stop()
        {
            _sequence?.Kill();
            _sequence = null;
            canvas.enabled = false;
        }

        private void HandlePlay(PlayBossIntroEvent evt)
        {
            _sequence?.Kill();

            bandImage.color = evt.color;
            nameShadow.effectColor = Color.Lerp(evt.color, Color.black, 0.55f);
            nameText.text = evt.bossName;
            portrait.sprite = evt.portrait;
            portrait.enabled = evt.portrait != null;

            RectTransform nameRect = nameText.rectTransform;
            RectTransform portraitRect = portrait.rectTransform;

            canvas.enabled = true;
            band.anchoredPosition = Vector2.zero;
            band.localScale = Vector3.one * startScale;
            SetX(nameRect, _nameX + ContentStartOffset);
            SetX(portraitRect, _portraitX + ContentStartOffset);
            // 스케일이 아니라 높이를 바꿔야 이름과 그림이 찌그러지지 않음
            band.sizeDelta = new Vector2(band.sizeDelta.x, _bandHeight);
            bandGroup.alpha = 0f;
            dim.color = Color.clear;

            _elapsed = 0f;
            // 시간은 Update에서 직접 진행하므로 자동 재생하지 않음
            _sequence = DOTween.Sequence().SetAutoKill(false).Pause()
                .Append(band.DOScale(1f, enterDuration).SetEase(Ease.OutCubic))
                .Join(bandGroup.DOFade(1f, enterDuration))
                .Join(dim.DOFade(dimAlpha, enterDuration))
                // OutBack: 목표를 살짝 지나쳤다가 돌아와서 튀어나오는 느낌
                .Append(nameRect.DOAnchorPosX(_nameX, contentDuration).SetEase(Ease.OutBack))
                .Join(portraitRect.DOAnchorPosX(_portraitX, contentDuration).SetEase(Ease.OutBack).SetDelay(0.1f))
                .AppendInterval(holdDuration)
                .Append(band.DOAnchorPosX(-bounceDistance, bounceDuration).SetEase(Ease.OutQuad))
                .Join(DoHeight(bounceHeight, bounceDuration).SetEase(Ease.OutQuad))
                .Append(band.DOAnchorPosX(exitDistance, exitDuration).SetEase(Ease.InQuad))
                .Join(DoHeight(exitHeight, exitDuration).SetEase(Ease.OutQuad))
                .Join(bandGroup.DOFade(0f, exitDuration).SetEase(Ease.InQuad))
                .Join(dim.DOFade(0f, exitDuration).SetEase(Ease.InQuad));
        }

        private Tween DoHeight(float height, float duration)
            => band.DOSizeDelta(new Vector2(band.sizeDelta.x, height), duration);

        private static void SetX(RectTransform rect, float x)
            => rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
    }
}
