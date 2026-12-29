using System;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>WallMaker의 튜토리얼용 복사본. 벽이 열릴 때 뒤에 플레이어가 있으므로 플레이어보다 앞에 그린다.</summary>
    public class TutorialWallMaker
    {
        private const string SortingLayer = "Effect";
        private const int SortingOrder = 1000;
        // 가운데와 화면 가장자리에 틈이 보이지 않도록 벽을 화면 절반보다 조금 크게 만든다.
        private const float SizeMargin = 1.05f;

        private readonly SquareMaker _squareMaker;
        private readonly GDHSoundPlayer _soundPlayer;
        private Transform _leftWall;
        private Transform _rightWall;

        public TutorialWallMaker(SquareMaker squareMaker, GDHSoundPlayer soundPlayer)
        {
            _squareMaker = squareMaker;
            _soundPlayer = soundPlayer;
        }

        /// <param name="onClosed">벽이 화면을 완전히 가렸을 때 호출된다.</param>
        public IEnumerator CloseAndOpen(Camera camera, Color color, float closeDuration, float holdDuration,
            float openDuration, Action onClosed)
        {
            if (_leftWall == null) _leftWall = CreateWall("Left Wall", camera.transform, color);
            if (_rightWall == null) _rightWall = CreateWall("Right Wall", camera.transform, color);

            float depth = camera.nearClipPlane + 1f;
            Vector3 corner = camera.transform.InverseTransformPoint(camera.ViewportToWorldPoint(new Vector3(1f, 1f, depth)));
            Vector3 wallSize = new(corner.x * SizeMargin, corner.y * 2f * SizeMargin, 1f);
            float closedX = corner.x * 0.5f;
            float openedX = corner.x + wallSize.x * 0.5f;

            _leftWall.localScale = wallSize;
            _rightWall.localScale = wallSize;
            PlaceWalls(openedX, depth);
            SetVisible(true);

            _soundPlayer.PlaySound("WallSlide");
            yield return SlideWalls(openedX, closedX, depth, closeDuration);
            onClosed?.Invoke();
            _soundPlayer.PlaySound("WallSlam");
            yield return new WaitForSeconds(holdDuration);
            _soundPlayer.PlaySound("WallOpen");
            yield return SlideWalls(closedX, openedX, depth, openDuration);

            _soundPlayer.StopSound();
            SetVisible(false);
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

        private void SetVisible(bool visible)
        {
            _leftWall.gameObject.SetActive(visible);
            _rightWall.gameObject.SetActive(visible);
        }

        private Transform CreateWall(string objectName, Transform parent, Color color)
        {
            GameObject wall = new(objectName);
            wall.transform.SetParent(parent, false);

            SpriteRenderer wallRenderer = wall.AddComponent<SpriteRenderer>();
            wallRenderer.sprite = _squareMaker.SquareSprite;
            wallRenderer.sharedMaterial = _squareMaker.SquareMaterial;
            wallRenderer.color = color;
            wallRenderer.sortingLayerName = SortingLayer;
            wallRenderer.sortingOrder = SortingOrder;
            return wall.transform;
        }
    }
}
