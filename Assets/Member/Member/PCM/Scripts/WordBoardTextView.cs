using GDH;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI.Table;

namespace PCM
{
    [RequireComponent(typeof(WordBoard))]
    public sealed class WordBoardTextView : MonoBehaviour
    {
        private const int FontResolution = 64;
        private const float CoverTiltDuration = 0.25f;
        private const float CoverFallDistance = 20f;

        [SerializeField] private TextMesh textPrefab;
        [SerializeField] private Font font;
        [SerializeField, Min(0.01f)] private float characterSize = 0.15f;
        [SerializeField, Min(1)] private int fontSize = 48;

        [Header("가림막")]
        [SerializeField] private Color coverColor = new(0.4f, 0.4f, 0.4f);
        [Tooltip("떨어지기 직전에 기울어지는 각도")]
        [SerializeField] private float coverTiltAngle = 12f;
        [SerializeField, Min(1f)] private float coverFallGravity = 30f;

        [SerializeField, Min(0f)] private float shakeRangeX = 0.3f;
        [SerializeField, Min(0f)] private float shakeRangeY = 0.3f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.3f;
        [SerializeField, Min(0f)] private float shakeDuration = 0.3f;

        private readonly List<TextMesh> pool = new();
        //private readonly List<>
        private WordBoard _board;
        private WordBoardHelper _helper;
        private Font runtimeFont;
        private TextMesh resultLabel;
        private bool dragging;
        private Vector2Int startCell;
        private SquareMaker _squareMaker;
        private Vector2 cellSpacing;
        private TextMesh conditionText;
        private SpriteRenderer cover;
        private Coroutine coverFall;
        private bool isCovering;
        private CinemachineImpulseSource impulseSource;

        private void Awake()
        {
            _board = GetComponent<WordBoard>();
        }

        private void OnEnable()
        {
            if (_squareMaker == null)
                _squareMaker = new SquareMaker();
            if (_helper == null)
                _helper = new WordBoardHelper();
            _board.BoardChanged += Refresh;
            _helper.OnTextChange += ChangeText;
            _helper.OnBoardSelected += InitBoard;
            _board.BoardChanged += FitCover;
            _helper.OnBoardStarted += DropCover;
            ActivateBoard();
        }

        private void OnDisable()
        {
            _board.BoardChanged -= Refresh;
            _helper.OnTextChange -= ChangeText;
            _helper.OnBoardSelected -= InitBoard;
            _board.BoardChanged -= FitCover;
            _helper.OnBoardStarted -= DropCover;
            HideCover();
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            foreach (TextMesh item in pool)
                item.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (runtimeFont != null) Destroy(runtimeFont);
        }
        public void ActivateBoard()
        {
            if (conditionText == null)
                conditionText = CreateText();
            conditionText.gameObject.SetActive(true);
            _board.Rebuild();
            ShowCover();
            _helper.BoardStart(_board.ConditionString);
        }
        private void InitBoard()
        {
            Refresh();
        }
        private void ChangeText(string s) => conditionText.text = s;
        private void Refresh()
        {
            if (_squareMaker.SquareSprite == null)
                _squareMaker.CreateSquareAssets();
            conditionText.anchor = TextAnchor.MiddleCenter;
            conditionText.alignment = TextAlignment.Center;
            conditionText.characterSize = characterSize;
            conditionText.fontSize = fontSize;
            conditionText.color = _board.BoardData.LetterColor;
            conditionText.text = _board.ConditionString;
            conditionText.transform.localPosition = new Vector3(
                0f,
                _board.Rows * 0.5f + _board.BoardData.BorderWidth * 2f,
                0f
                );

            Vector2 boardSize = new(_board.Columns * _board.BoardData.CellSize.x, _board.Rows * _board.BoardData.CellSize.y);
            BoardDataSO data = _board.BoardData;

            cellSpacing = new Vector2(data.CellSize.x, data.CellSize.y);

            _squareMaker.CreateSquare("Background", _board.transform, Vector2.zero, boardSize + Vector2.one * (data.BorderWidth * 2f),
               data.LineColor, data.SortingOrder);

            Vector2 firstCell = new((data.CellSize.x - boardSize.x) * 0.5f, (boardSize.y - data.CellSize.y) * 0.5f);

            for (int y = 0; y < _board.Rows; y++)
            {
                for (int x = 0; x < _board.Columns; x++)
                {
                    //Vector2 position = firstCell + new Vector2(x * data.CellSize.x, -y * data.CellSize.y);
                    //CreateCell(x, y, position);
                }
            }
            dragging = false;
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            int used = 0;
            for (int row = 0; row < _board.Rows; row++)
            {
                for (int column = 0; column < _board.Columns; column++)
                {
                    if (!_board.TryGetLetter(row, column, out string letter)) continue;

                    Vector2 position = firstCell + new Vector2(column * data.CellSize.x, -row * data.CellSize.y);
                    CreateCell(column, row, position);

                    if (used == pool.Count) pool.Add(CreateText());
                    TextMesh item = pool[used++];
                    item.fontSize = FontResolution;
                    item.characterSize = Mathf.Min(data.CellSize.x, data.CellSize.y) * 0.5f * 10f / FontResolution;
                    item.text = letter;
                    item.color = data.LetterColor;
                    item.gameObject.SetActive(true);
                    item.transform.localPosition = new Vector3(
                        (column - (_board.Columns - 1) * 0.5f) * cellSpacing.x,
                        ((_board.Rows - 1) * 0.5f - row) * cellSpacing.y,
                        0f);
                }
            }
            for (int i = used; i < pool.Count; i++)
                pool[i].gameObject.SetActive(false);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || isCovering) return;

            bool onBoard = TryHit(mouse.position.ReadValue(), out Vector2Int cell);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                dragging = onBoard;
                startCell = cell;
            }

            bool straight = onBoard && (startCell.x == cell.x || startCell.y == cell.y);
            if (dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                dragging = false;
                PaintSelection(false, cell);
                if (straight && _board.SelectLine(startCell, cell, out WordBoard.Cell result))
                    ShowResult($"{result.Power:0.##}점");
                else if (resultLabel != null)
                    resultLabel.gameObject.SetActive(false);
            }
            else if (dragging)
            {
                if (!mouse.leftButton.isPressed) dragging = false;
                PaintSelection(dragging && straight, cell);
            }
        }

        private bool TryHit(Vector2 screenPoint, out Vector2Int cell)
        {
            cell = default;
            Camera camera = Camera.main;
            if (camera == null || cellSpacing.x <= 0f || cellSpacing.y <= 0f) return false;
            var plane = new Plane(transform.forward, transform.position);
            Ray ray = camera.ScreenPointToRay(screenPoint);
            if (!plane.Raycast(ray, out float distance)) return false;

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            cell.x = Mathf.FloorToInt(local.x / cellSpacing.x + _board.Columns * 0.5f);
            cell.y = Mathf.FloorToInt(-local.y / cellSpacing.y + _board.Rows * 0.5f);
            return _board.TryGetLetter(cell.y, cell.x, out _);
        }

        private void PaintSelection(bool visible, Vector2Int end)
        {
            for (int row = 0; row < _board.Rows; row++)
                for (int column = 0; column < _board.Columns; column++)
                {
                    bool inside = visible &&
                        column >= Mathf.Min(startCell.x, end.x) && column <= Mathf.Max(startCell.x, end.x) &&
                        row >= Mathf.Min(startCell.y, end.y) && row <= Mathf.Max(startCell.y, end.y);
                    pool[row * _board.Columns + column].color = inside ? _board.BoardData.SelectedColor : _board.BoardData.LetterColor;
                }
        }

        private void ShowResult(string message)
        {
            if (resultLabel == null)
            {
                resultLabel = CreateText();
                resultLabel.name = "Word Result";
            }
            resultLabel.transform.localPosition =
                new Vector3(0f, -(_board.Rows * 0.5f + _board.BoardData.BorderWidth * 2f), 0f);
            resultLabel.text = message;
            resultLabel.gameObject.SetActive(true);
        }

        private TextMesh CreateText()
        {
            TextMesh item;
            if (textPrefab != null)
            {
                item = Instantiate(textPrefab, transform, false);
            }
            else
            {
                GameObject label = new GameObject("Word Text", typeof(MeshRenderer));
                label.transform.SetParent(transform, false);
                item = label.AddComponent<TextMesh>();
            }

            item.gameObject.SetActive(false);
            item.anchor = TextAnchor.MiddleCenter;
            item.alignment = TextAlignment.Center;
            item.characterSize = characterSize;
            item.fontSize = fontSize;

            Font displayFont = font;
            if (displayFont == null && textPrefab == null)
            {
                if (runtimeFont == null)
                    runtimeFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, fontSize);
                displayFont = runtimeFont;
            }

            if (displayFont != null)
            {
                item.font = displayFont;
                item.GetComponent<MeshRenderer>().sharedMaterial = displayFont.material;
            }
            return item;
        }
        private void CreateCell(int x, int y, Vector2 position)
        {
            GameObject cell = new($"Cell ({x}, {y})");
            cell.transform.SetParent(_board.transform, false);
            cell.transform.localPosition = position;

            BoardDataSO data = _board.BoardData;

            _squareMaker.CreateSquare("Square", cell.transform, Vector2.zero, data.CellSize - Vector2.one * data.LineWidth, data.CellColor,
                data.SortingOrder + 1);
        }

        private void ShowCover()
        {
            HideCover();
            if (cover == null) cover = CreateCover();

            isCovering = true;
            cover.transform.localPosition = Vector3.zero;
            cover.transform.localRotation = Quaternion.identity;
            cover.gameObject.SetActive(true);
            FitCover();
        }

        // 처음에는 판이 만들어지기 전에 가림막이 먼저 생기므로, 판이 바뀔 때마다 크기를 다시 맞춘다.
        private void FitCover()
        {
            if (!isCovering) return;

            BoardDataSO data = _board.BoardData;
            Vector2 boardSize = new(_board.Columns * data.CellSize.x, _board.Rows * data.CellSize.y);
            Vector2 coverSize = boardSize + Vector2.one * (data.BorderWidth * 2f);
            cover.transform.localScale = new Vector3(coverSize.x - _board.BoardData.BorderWidth * 2, 
                coverSize.y - _board.BoardData.BorderWidth * 2,
                1f);

            int letterOrder = pool.Count > 0 ? pool[0].GetComponent<MeshRenderer>().sortingOrder : 0;
            cover.sortingOrder = Mathf.Max(data.SortingOrder + 1, letterOrder) + 1;
            // 기울어진 모서리가 막 공개된 조건 글자를 가리지 않게 한다.
            conditionText.GetComponent<MeshRenderer>().sortingOrder = cover.sortingOrder + 1;
        }

        private void DropCover()
        {
            if (!isCovering || coverFall != null) return;

            coverFall = StartCoroutine(FallCover());
        }

        private IEnumerator FallCover()
        {
            ShakeCamera();
            yield return new WaitForSeconds(shakeDuration);
            isCovering = false;

            Transform coverTransform = cover.transform;
            float randomizedAngle = Random.Range(-coverTiltAngle, coverTiltAngle + 1);
            for (float time = 0f; time < CoverTiltDuration; time += Time.deltaTime)
            {
                float angle = Mathf.SmoothStep(0f, randomizedAngle, time / CoverTiltDuration);
                coverTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }

            float speed = 0f;
            while (coverTransform.localPosition.y > -CoverFallDistance)
            {
                speed += coverFallGravity * Time.deltaTime;
                coverTransform.localPosition += Vector3.down * (speed * Time.deltaTime);
                coverTransform.Rotate(0f, 0f, randomizedAngle * Time.deltaTime);
                yield return null;
            }

            HideCover();
        }
        private void ShakeCamera()
        {
            if (shakeStrength <= 0f || shakeDuration <= 0f) return;
            if (impulseSource == null) impulseSource = CreateImpulseSource();

            impulseSource.ImpulseDefinition.ImpulseDuration = shakeDuration;
            float x = Random.Range(-shakeRangeX, shakeRangeX);
            float y = Random.Range(-shakeRangeY, shakeRangeY);
            impulseSource.GenerateImpulseWithVelocity(new Vector3(x, y) * shakeStrength);
        }
        private CinemachineImpulseSource CreateImpulseSource()
        {
            CinemachineImpulseSource source = gameObject.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble,
                // 코드로 만들면 기본값이 신호 에셋이 필요한 Legacy라서 직접 지정해야 한다.
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform
            };
            return source;
        }

        private void HideCover()
        {
            isCovering = false;
            if (coverFall != null) StopCoroutine(coverFall);
            coverFall = null;
            if (cover != null) cover.gameObject.SetActive(false);
        }

        private SpriteRenderer CreateCover()
        {
            if (_squareMaker.SquareSprite == null)
                _squareMaker.CreateSquareAssets();

            GameObject coverObject = new("Cover");
            coverObject.transform.SetParent(transform, false);

            SpriteRenderer coverRenderer = coverObject.AddComponent<SpriteRenderer>();
            coverRenderer.sprite = _squareMaker.SquareSprite;
            coverRenderer.sharedMaterial = _squareMaker.SquareMaterial;
            coverRenderer.color = coverColor;
            return coverRenderer;
        }
    }
}
