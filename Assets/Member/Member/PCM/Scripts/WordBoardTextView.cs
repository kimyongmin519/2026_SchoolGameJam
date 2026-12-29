using GDH;
using GGMLib.CoreLibrary;
using JJK.SceneLoad;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI.Table;

namespace PCM
{
    [RequireComponent(typeof(WordBoard), typeof(WordBoardHelper))]
    public sealed class WordBoardTextView : MonoBehaviour
    {
        private const int FontResolution = 64;

        [SerializeField] private TextMesh textPrefab;
        [SerializeField] private Font font;
        [SerializeField, Min(0.01f)] private float characterSize = 0.15f;
        [SerializeField, Min(1)] private int fontSize = 48;

        [Header("보드 배경")]
        [SerializeField] private bool showBoardBackground;
        [SerializeField] private Color boardBackgroundColor = new(0.14117648f, 0.14117648f, 0.14117648f, 1f);
        [SerializeField] private Color boardOutlineColor = new(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField, Min(0f)] private float boardOutlineWidth = 0.04f;

        [Header("가림막")]
        [SerializeField] private Color coverColor = new(0.4f, 0.4f, 0.4f);
        [Tooltip("떨어지기 직전에 기울어지는 각도")]
        [SerializeField] private float coverTiltAngle = 12f;
        [SerializeField, Min(1f)] private float coverFallGravity = 30f;
        [SerializeField] private float shakeDuration = 0.3f;

        [SerializeField] private FeedbackPlayer impulseFeedback;

        [Header("벽")]
        [SerializeField] private Color wallColor = Color.black;
        [Tooltip("단어를 고르거나 시간이 끝난 뒤 벽이 닫히기 전까지 기다리는 시간")]
        [SerializeField, Min(0f)] private float wallStartDelay = 0.8f;
        [SerializeField, Min(0.01f)] private float wallCloseDuration = 0.15f;
        [Tooltip("벽이 닫힌 채로 멈춰 있는 시간")]
        [SerializeField, Min(0f)] private float wallHoldDuration = 0.2f;
        [SerializeField, Min(0.01f)] private float wallOpenDuration = 0.3f;

        private readonly List<TextMesh> pool = new();
        //private readonly List<>
        private WordBoard _board;
        private WordBoardHelper _helper;
        private Font runtimeFont;
        private TextMesh resultLabel;
        private TextMesh timeLabel;
        private bool dragging;
        private Vector2Int startCell;
        private SquareMaker _squareMaker;
        private Vector2 cellSpacing;
        private TextMesh conditionText;
        private CoverMaker _coverMaker;
        private WallMaker _wallMaker;
        private Transform boardRoot;
        private bool isRoundOver;
        private bool _selectedWord;
        [SerializeField] private UI.PauseMenu settingsMenu;
        private bool settingsOpen;
        private float previousTimeScale;

        public event System.Action<bool> RoundFinished;

        private void Awake()
        {
            _board = GetComponent<WordBoard>();
            if (settingsMenu) settingsMenu.BindBoard(ToggleSettings);
        }

        private void Start()
        {
            if (settingsMenu) settingsMenu.ApplySavedMixerVolumes();
        }

        private void OnEnable()
        {
            if (_squareMaker == null)
                _squareMaker = new SquareMaker();
            if (_helper == null)
                _helper = GetComponent<WordBoardHelper>();
            if (_coverMaker == null)
                _coverMaker = new CoverMaker(_squareMaker, _board.BoardData, this);
            if (_wallMaker == null)
                _wallMaker = new WallMaker(_squareMaker, this);
            _board.BoardChanged += Refresh;
            _helper.OnTextChange += ChangeText;
            _helper.OnTimeChanged += ShowTime;
            _board.BoardChanged += FitCover;
            _helper.OnBoardStarted += DropCover;
            _coverMaker.OnCoverDropped += StartTimer;
            _board.WordSelected.AddListener(_helper.HandleTextResult);
            _helper.OnBoardSelected += HandleSelected;
            _helper.OnBoardTimeEnded += CloseBoard;
            _wallMaker.OnWallEventEnd += HandleRoundFinished;
            ActivateBoard();
        }
        [ContextMenu("Play")]
        private void Play()
        {
            ActivateBoard();
        }
        private void OnDisable()
        {
            if (settingsOpen) ToggleSettings();
            _board.BoardChanged -= Refresh;
            _helper.OnTextChange -= ChangeText;
            _helper.OnTimeChanged -= ShowTime;
            _board.BoardChanged -= FitCover;
            _helper.OnBoardStarted -= DropCover;
            _coverMaker.OnCoverDropped -= StartTimer;
            _board.WordSelected.RemoveListener(_helper.HandleTextResult);
            _helper.OnBoardSelected -= HandleSelected;
            _helper.OnBoardTimeEnded -= CloseBoard;
            _wallMaker.OnWallEventEnd -= HandleRoundFinished;
            _helper.TimerStop();
            _wallMaker.HideWalls();
            _coverMaker.HideCover();
            HideBoard();
        }

        private void OnDestroy()
        {
            if (runtimeFont != null) Destroy(runtimeFont);
        }
        public void ActivateBoard()
        {
            isRoundOver = false;
            _selectedWord = false;
            _helper.TimerStop();
            _wallMaker.HideWalls();
            if (timeLabel != null) timeLabel.gameObject.SetActive(false);
            if (conditionText == null)
                conditionText = CreateText();
            conditionText.gameObject.SetActive(true);
            _board.Rebuild();
            _coverMaker.ShowCover(coverColor);
            FitCover();
            _helper.BoardStart(WordConditionHandler.ConditionString);
        }
        private void ChangeText(string s) => conditionText.text = s;
        private void Refresh()
        {
            if (_squareMaker.SquareSprite == null)
                _squareMaker.CreateSquareAssets();
            if (conditionText == null)
                return;
            conditionText.anchor = TextAnchor.MiddleCenter;
            conditionText.alignment = TextAlignment.Center;
            conditionText.characterSize = characterSize;
            conditionText.fontSize = fontSize;
            conditionText.color = _board.BoardData.LetterColor;
            conditionText.text = WordConditionHandler.ConditionString;
            UI.PauseMenu.SaveBoardSnapshot(_board);
            conditionText.transform.localPosition = new Vector3(
                0f,
                _board.Rows * 0.5f + _board.BoardData.BorderWidth * 2f,
                0f
                );

            Vector2 boardSize = new(_board.Columns * _board.BoardData.CellSize.x, _board.Rows * _board.BoardData.CellSize.y);
            BoardDataSO data = _board.BoardData;

            cellSpacing = new Vector2(data.CellSize.x, data.CellSize.y);

            if (boardRoot != null) Destroy(boardRoot.gameObject);
            boardRoot = new GameObject("Board").transform;
            boardRoot.SetParent(_board.transform, false);
            if (showBoardBackground)
            {
                // 가림막과 바깥 크기를 맞추고 외곽선은 판 안쪽에 그린다.
                float outlineWidth = Mathf.Clamp(boardOutlineWidth, 0f,
                    Mathf.Min(boardSize.x, boardSize.y) * 0.5f - 0.001f);
                Vector2 backgroundSize = boardSize - Vector2.one * (outlineWidth * 2f);
                _squareMaker.CreateSquare("Background Outline", boardRoot, Vector2.zero,
                    boardSize, boardOutlineColor, data.SortingOrder - 2);
                _squareMaker.CreateSquare("Background Panel", boardRoot, Vector2.zero,
                    backgroundSize, boardBackgroundColor, data.SortingOrder - 1);
            }
            else
            {
                _squareMaker.CreateSquare("Background", boardRoot, Vector2.zero,
                    boardSize + Vector2.one * (data.BorderWidth * 2f), data.LineColor, data.SortingOrder);
            }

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
                    if (!showBoardBackground)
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
            if (settingsMenu)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    if (!settingsOpen && (SceneLoader.IsLoading || _wallMaker.IsTransitioning)) return;

                    settingsMenu.PlayClickSound();
                    ToggleSettings();
                    return;
                }
                if (settingsMenu.gameObject.activeInHierarchy)
                {
                    if (dragging) PaintSelection(false, startCell);
                    dragging = false;
                    return;
                }
            }

            var mouse = Mouse.current;
            if (mouse == null || _coverMaker.IsCovering || isRoundOver) return;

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
                {
                    UI.PauseMenu.SaveBoardSnapshot(_board, result, startCell, cell);
                    ShowResult($"{result.Power:0.##}데미지");
                }
                else if (resultLabel != null)
                    resultLabel.gameObject.SetActive(false);
            }
            else if (dragging)
            {
                if (!mouse.leftButton.isPressed) dragging = false;
                PaintSelection(dragging && straight, cell);
            }
        }

        private void ToggleSettings()
        {
            if (!settingsOpen && (SceneLoader.IsLoading || _wallMaker.IsTransitioning)) return;

            settingsOpen = !settingsOpen;
            if (settingsOpen)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                if (dragging) PaintSelection(false, startCell);
                dragging = false;
            }
            else
            {
                Time.timeScale = previousTimeScale;
            }
            if (settingsMenu) settingsMenu.SetOpen(settingsOpen);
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

        private void ShowTime(float remainingTime)
        {
            if (timeLabel == null)
            {
                timeLabel = CreateText();
                timeLabel.name = "Time Text";
                timeLabel.anchor = TextAnchor.UpperLeft;
                timeLabel.color = _board.BoardData.LetterColor;
            }

            // 판의 오른쪽 위 모서리 옆에 붙인다.
            BoardDataSO data = _board.BoardData;
            timeLabel.transform.localPosition = new Vector3(
                _board.Columns * data.CellSize.x * 0.5f + data.CellSize.x * 0.5f,
                _board.Rows * data.CellSize.y * 0.5f,
                0f);
            float num = Mathf.Ceil(remainingTime * 10) / 10;
            timeLabel.text = remainingTime != 0 ? num.ToString() : "시간 끝 :(";
            timeLabel.gameObject.SetActive(true);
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
            cell.transform.SetParent(boardRoot, false);
            cell.transform.localPosition = position;

            BoardDataSO data = _board.BoardData;

            _squareMaker.CreateSquare("Square", cell.transform, Vector2.zero, data.CellSize - Vector2.one * data.LineWidth, data.CellColor,
                data.SortingOrder + 1);
        }

        private void FitCover()
        {
            if (!_coverMaker.IsCovering) return;

            int letterOrder = pool.Count > 0 ? pool[0].GetComponent<MeshRenderer>().sortingOrder : 0;
            _coverMaker.FitCover(_board.Columns, _board.Rows, letterOrder);
            // 기울어진 모서리가 막 공개된 조건 글자를 가리지 않게 한다.
            conditionText.GetComponent<MeshRenderer>().sortingOrder = _coverMaker.SortingOrder + 1;
        }

        private void DropCover()
        {
            _coverMaker.DropCover(impulseFeedback, shakeDuration, coverTiltAngle, coverFallGravity);
        }

        private void StartTimer()
        {
            if (!isRoundOver) _helper.TimerStart();
        }
        private void HandleSelected()
        {
            _selectedWord = true;
            conditionText.text = "단어 선택 완료!";
            CloseBoard();
        }
        private void CloseBoard()
        {
            if (isRoundOver) return;

            isRoundOver = true;
            if (dragging) PaintSelection(false, startCell);
            dragging = false;
            _wallMaker.CloseAndOpen(Camera.main, wallColor, wallStartDelay, wallCloseDuration, wallHoldDuration,
                wallOpenDuration, HideBoard);
        }

        private void HandleRoundFinished() => RoundFinished?.Invoke(_selectedWord);

        private void HideBoard()
        {
            if (boardRoot != null) Destroy(boardRoot.gameObject);
            boardRoot = null;
            if (conditionText != null) conditionText.gameObject.SetActive(false);
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            if (timeLabel != null) timeLabel.gameObject.SetActive(false);
            foreach (TextMesh item in pool)
                item.gameObject.SetActive(false);
        }
    }
}
