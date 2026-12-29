using GGMLib.CoreLibrary;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>CoverMaker의 튜토리얼용 복사본. 덮개가 항상 같은 각도로 기울어 떨어진다.</summary>
    public class TutorialCoverMaker
    {
        private const float TiltDuration = 0.25f;
        private const float FallDistance = 20f;

        private readonly SquareMaker _squareMaker;
        private readonly BoardDataSO _boardData;
        private readonly MonoBehaviour _owner;
        private SpriteRenderer _cover;
        private Coroutine _coverFall;

        public event System.Action OnCoverDropped;
        public bool IsCovering { get; private set; }
        public int SortingOrder => _cover.sortingOrder;

        public TutorialCoverMaker(SquareMaker squareMaker, BoardDataSO so, MonoBehaviour owner)
        {
            _squareMaker = squareMaker;
            _boardData = so;
            _owner = owner;
        }

        public void ShowCover(Color color, int columns, int rows, int letterOrder)
        {
            HideCover();
            if (_cover == null) _cover = CreateCover(color);

            IsCovering = true;
            Transform coverTransform = _cover.transform;
            coverTransform.localPosition = Vector3.zero;
            coverTransform.localRotation = Quaternion.identity;
            coverTransform.localScale = new Vector3(columns * _boardData.CellSize.x, rows * _boardData.CellSize.y, 1f);
            _cover.sortingOrder = Mathf.Max(_boardData.SortingOrder + 1, letterOrder) + 1;
            _cover.gameObject.SetActive(true);
        }

        public void DropCover(FeedbackPlayer feedback, float delay, float tiltAngle, float fallGravity)
        {
            if (!IsCovering || _coverFall != null) return;

            _coverFall = _owner.StartCoroutine(FallCover(feedback, delay, tiltAngle, fallGravity));
        }

        public void HideCover()
        {
            IsCovering = false;
            if (_coverFall != null) _owner.StopCoroutine(_coverFall);
            _coverFall = null;
            if (_cover != null) _cover.gameObject.SetActive(false);
        }

        private IEnumerator FallCover(FeedbackPlayer feedback, float delay, float tiltAngle, float fallGravity)
        {
            feedback.PlayAllFeedbacks();
            yield return new WaitForSeconds(delay);
            IsCovering = false;

            Transform coverTransform = _cover.transform;
            for (float time = 0f; time < TiltDuration; time += Time.deltaTime)
            {
                float angle = Mathf.SmoothStep(0f, tiltAngle, time / TiltDuration);
                coverTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }

            float speed = 0f;
            while (coverTransform.localPosition.y > -FallDistance)
            {
                speed += fallGravity * Time.deltaTime;
                coverTransform.localPosition += Vector3.down * (speed * Time.deltaTime);
                coverTransform.Rotate(0f, 0f, tiltAngle * Time.deltaTime);
                yield return null;
            }

            HideCover();
            OnCoverDropped?.Invoke();
        }

        private SpriteRenderer CreateCover(Color color)
        {
            GameObject coverObject = new("Cover");
            coverObject.transform.SetParent(_owner.transform, false);

            SpriteRenderer coverRenderer = coverObject.AddComponent<SpriteRenderer>();
            coverRenderer.sprite = _squareMaker.SquareSprite;
            coverRenderer.sharedMaterial = _squareMaker.SquareMaterial;
            coverRenderer.color = color;
            return coverRenderer;
        }
    }
}
