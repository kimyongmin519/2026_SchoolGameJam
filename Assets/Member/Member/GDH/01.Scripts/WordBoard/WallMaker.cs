using System;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>카메라 양쪽에서 벽을 닫았다가 다시 연다.</summary>
    public class WallMaker
    {
        public Action OnWallEventEnd;
        private const int SortingOrder = 1000;
        // 가운데와 화면 가장자리에 틈이 보이지 않도록 벽을 화면 절반보다 조금 크게 만든다.
        private const float SizeMargin = 1.05f;

        private GDHSoundPlayer soundPlayer;
        private SquareMaker _squareMaker;
        private MonoBehaviour _owner;
        private Transform _leftWall;
        private Transform _rightWall;
        private Coroutine _moving;

        public bool IsTransitioning => _leftWall != null && _leftWall.gameObject.activeSelf;

        public WallMaker(SquareMaker squareMaker, MonoBehaviour owner)
        {
            _squareMaker = squareMaker;
            _owner = owner;
            soundPlayer = owner.GetComponentInChildren<GDHSoundPlayer>();
        }

        /// <param name="startDelay">벽이 움직이기 전에 기다리는 시간</param>
        /// <param name="onClosed">벽이 화면을 완전히 가렸을 때 호출된다.</param>
        public void CloseAndOpen(Camera camera, Color color, float startDelay, float closeDuration, float holdDuration,
            float openDuration, Action onClosed)
        {
            HideWalls();
            if (_leftWall == null) _leftWall = CreateWall("Left Wall", camera.transform, color);
            if (_rightWall == null) _rightWall = CreateWall("Right Wall", camera.transform, color);

            _moving = _owner.StartCoroutine(
                MoveWalls(camera, startDelay, closeDuration, holdDuration, openDuration, onClosed));
        }

        public void HideWalls()
        {
            if (_moving != null) _owner.StopCoroutine(_moving);
            _moving = null;
            if (_leftWall != null) _leftWall.gameObject.SetActive(false);
            if (_rightWall != null) _rightWall.gameObject.SetActive(false);
        }

        private IEnumerator MoveWalls(Camera camera, float startDelay, float closeDuration, float holdDuration,
            float openDuration, Action onClosed)
        {
            yield return new WaitForSeconds(startDelay);

            //float depth = camera.nearClipPlane + 1f;
            //Vector3 corner = camera.transform.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1f, 1f, depth)));
            //Vector3 wallSize = new(corner.x * SizeMargin, corner.y * 2f * SizeMargin, 1f);
            //float closedX = corner.x * 0.5f;
            //float openedX = corner.x + wallSize.x * 0.5f;

            //_leftWall.localScale = wallSize;
            //_rightWall.localScale = wallSize;
            //PlaceWalls(openedX, depth);
            //_leftWall.gameObject.SetActive(true);
            //_rightWall.gameObject.SetActive(true);

            //soundPlayer.PlaySound("WallSlide");
            //yield return SlideWalls(openedX, closedX, depth, closeDuration);
            //onClosed?.Invoke();
            //soundPlayer.PlaySound("WallSlam");
            //yield return new WaitForSeconds(holdDuration);
            //soundPlayer.PlaySound("WallOpen");
            //yield return SlideWalls(closedX, openedX, depth, openDuration);

            //soundPlayer.StopSound();
            _moving = null;
            HideWalls();
            OnWallEventEnd?.Invoke();
        }

        private IEnumerator SlideWalls(float from, float to, float depth, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float progress = time / duration;
                PlaceWalls(Mathf.Lerp(from, to, progress * progress), depth);
                yield return null;
            }
            PlaceWalls(to, depth);
        }

        private void PlaceWalls(float x, float depth)
        {
            _leftWall.localPosition = new Vector3(-x, 0f, depth);
            _rightWall.localPosition = new Vector3(x, 0f, depth);
        }

        private Transform CreateWall(string objectName, Transform parent, Color color)
        {
            if (_squareMaker.SquareSprite == null)
                _squareMaker.CreateSquareAssets();

            GameObject wall = new(objectName);
            wall.transform.SetParent(parent, false);
            wall.SetActive(false);

            SpriteRenderer wallRenderer = wall.AddComponent<SpriteRenderer>();
            wallRenderer.sprite = _squareMaker.SquareSprite;
            wallRenderer.sharedMaterial = _squareMaker.SquareMaterial;
            wallRenderer.color = color;
            wallRenderer.sortingOrder = SortingOrder;
            return wall.transform;
        }
    }
}
