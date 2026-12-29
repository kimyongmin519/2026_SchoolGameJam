using GGMLib.CoreLibrary;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>단어판을 가리는 덮개를 만들고, 보여 주고, 떨어뜨린다.</summary>
    public class CoverMaker
    {
        private const float TiltDuration = 0.25f;
        private const float FallDistance = 20f;

        private SquareMaker _squareMaker;
        private BoardDataSO _boardData;
        private MonoBehaviour _owner;
        private SpriteRenderer _cover;
        private Coroutine _coverFall;

        public event System.Action OnCoverDropped;
        public bool IsCovering { get; private set; }
        public int SortingOrder => _cover.sortingOrder;
        public CoverMaker(SquareMaker squareMaker, BoardDataSO so, MonoBehaviour owner)
        {
            _squareMaker = squareMaker;
            _boardData = so;
            _owner = owner;
        }

        public void ShowCover(Color color)
        {
            HideCover();
            if (_cover == null) _cover = CreateCover(color);

            IsCovering = true;
            _cover.transform.localPosition = Vector3.zero;
            _cover.transform.localRotation = Quaternion.identity;
            _cover.gameObject.SetActive(true);
        }

        public void FitCover(int columns, int rows, int letterOrder)
        {
            if (!IsCovering) return;

            _cover.transform.localScale = new Vector3(columns * _boardData.CellSize.x, rows * _boardData.CellSize.y, 1f);
            _cover.sortingOrder = Mathf.Max(_boardData.SortingOrder + 1, letterOrder) + 1;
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
            float randomizedAngle = Random.Range(-tiltAngle, tiltAngle + 1);
            for (float time = 0f; time < TiltDuration; time += Time.deltaTime)
            {
                float angle = Mathf.SmoothStep(0f, randomizedAngle, time / TiltDuration);
                coverTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }

            float speed = 0f;
            while (coverTransform.localPosition.y > -FallDistance)
            {
                speed += fallGravity * Time.deltaTime;
                coverTransform.localPosition += Vector3.down * (speed * Time.deltaTime);
                coverTransform.Rotate(0f, 0f, randomizedAngle * Time.deltaTime);
                yield return null;
            }

            HideCover();
            OnCoverDropped?.Invoke();
        }
        private SpriteRenderer CreateCover(Color color)
        {
            if (_squareMaker.SquareSprite == null)
                _squareMaker.CreateSquareAssets();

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
