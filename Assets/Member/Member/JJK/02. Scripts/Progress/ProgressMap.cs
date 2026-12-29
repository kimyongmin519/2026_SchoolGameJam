using System;
using DG.Tweening;
using PCM.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JJK.Progress
{
    // 새로 클리어한 라운드가 있으면 노드를 칠하고, 다음 노드까지 선을 이으며 핀을 옮김
    public class ProgressMap : MonoBehaviour
    {
        [Tooltip("라운드 순서대로. 씬에서 노드를 옮기면 선과 핀도 따라감")]
        [SerializeField] private Image[] nodes;
        [Tooltip("노드 사이마다 복제해서 쓰는 선")]
        [SerializeField] private RectTransform line;
        [SerializeField] private RectTransform pin;
        [SerializeField] private Text roundText;

        [Header("색")]
        [SerializeField] private Color clearedColor = new(0.3f, 0.75f, 0.24f);
        [SerializeField] private Color currentColor = Color.white;
        [SerializeField] private Color lockedColor = new(0.42f, 0.45f, 0.55f);

        [Header("연출")]
        [Tooltip("씬 전환이 다 열릴 때까지 기다리는 시간")]
        [SerializeField, Min(0f)] private float startDelay = 0.8f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.35f;
        [SerializeField, Min(0.01f)] private float connectDuration = 0.8f;
        [SerializeField, Min(0f)] private float pinJumpHeight = 90f;

        // 화면이 잠깐 멈춰도(씬 로딩, 에디터 메뉴) 연출이 건너뛰지 않도록 한 프레임에 이만큼만 진행
        private const float MaxStep = 1f / 30f;

        private RectTransform[] _lines;
        private Vector2 _pinOffset;
        private Sequence _sequence;

        public event Action PresentationFinished;

        private int PlayableNodeCount => Mathf.Min(nodes.Length, StageProgress.StageCount);

        private void Awake()
        {
            _pinOffset = pin.anchoredPosition - nodes[0].rectTransform.anchoredPosition;

            _lines = new RectTransform[nodes.Length - 1];
            for (int i = 0; i < _lines.Length; i++)
            {
                Vector2 from = nodes[i].rectTransform.anchoredPosition;
                Vector2 to = nodes[i + 1].rectTransform.anchoredPosition;

                _lines[i] = Instantiate(line, line.parent);
                _lines[i].anchoredPosition = from;
                _lines[i].localRotation = Quaternion.FromToRotation(Vector3.right, to - from);
            }

            line.gameObject.SetActive(false);
        }

        private void Start()
        {
            StageProgress.ShownCount = Mathf.Clamp(StageProgress.ShownCount, 0, StageProgress.ClearedCount);
            ShowImmediately(StageProgress.ShownCount);
            PlayNewClears(startDelay);
        }

        private void Update()
        {
            if (_sequence != null && !PauseMenu.IsOpen)
                _sequence.ManualUpdate(0f, Mathf.Min(Time.unscaledDeltaTime, MaxStep));
        }

        private void ShowImmediately(int cleared)
        {
            int current = Mathf.Min(cleared, PlayableNodeCount - 1);

            for (int i = 0; i < nodes.Length; i++)
                nodes[i].color = i < cleared ? clearedColor : i == current && cleared < PlayableNodeCount ? currentColor : lockedColor;
            for (int i = 0; i < _lines.Length; i++)
                SetLineLength(_lines[i], i < Mathf.Min(cleared, PlayableNodeCount - 1) ? GetDistance(i) : 0f);

            pin.anchoredPosition = nodes[current].rectTransform.anchoredPosition + _pinOffset;
            SetRound(current);
            if (cleared >= PlayableNodeCount) ShowCompleted();
        }

        private void PlayNewClears(float delay)
        {
            int cleared = Mathf.Min(StageProgress.ClearedCount, PlayableNodeCount);
            if (_sequence != null) return;

            _sequence = DOTween.Sequence().SetUpdate(UpdateType.Manual, true).SetLink(gameObject).AppendInterval(delay);
            for (int i = StageProgress.ShownCount; i < cleared; i++)
                AppendClear(i);

            _sequence.OnComplete(() =>
            {
                _sequence = null;
                StageProgress.ShownCount = cleared;
                if (StageProgress.ShownCount < Mathf.Min(StageProgress.ClearedCount, PlayableNodeCount))
                    PlayNewClears(0f);
                else
                    PresentationFinished?.Invoke();
            });
        }

        private void AppendClear(int index)
        {
            AppendPop(nodes[index], clearedColor);
            if (index == PlayableNodeCount - 1)
            {
                _sequence.AppendCallback(ShowCompleted);
                return;
            }

            Image next = nodes[index + 1];
            _sequence.Append(_lines[index]
                .DOSizeDelta(new Vector2(GetDistance(index), line.sizeDelta.y), connectDuration).SetEase(Ease.InOutQuad));
            _sequence.Join(pin
                .DOJumpAnchorPos(next.rectTransform.anchoredPosition + _pinOffset, pinJumpHeight, 1, connectDuration)
                .SetEase(Ease.InOutQuad));
            _sequence.AppendCallback(() => SetRound(index + 1));
            AppendPop(next, currentColor);
        }

        private void AppendPop(Image node, Color color)
        {
            _sequence.Append(node.DOColor(color, popDuration * 0.5f));
            _sequence.Join(node.rectTransform.DOPunchScale(Vector3.one * 0.35f, popDuration, 1, 0f));
        }

        private float GetDistance(int index)
            => Vector2.Distance(nodes[index].rectTransform.anchoredPosition, nodes[index + 1].rectTransform.anchoredPosition);

        private void SetLineLength(RectTransform target, float length)
            => target.sizeDelta = new Vector2(length, line.sizeDelta.y);

        private void SetRound(int index) => roundText.text = $"제 {index + 1}라운드";

        private void ShowCompleted() => roundText.text = "준비된 보스 클리어 완료!";

        private void OnDestroy()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        [ContextMenu("다음 라운드 클리어 (Play Mode)")]
        private void ClearForTest()
        {
            StageProgress.Clear();
            PlayNewClears(0f);
        }
    }
}
