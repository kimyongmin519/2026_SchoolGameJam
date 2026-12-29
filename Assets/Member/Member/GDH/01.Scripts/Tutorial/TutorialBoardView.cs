using GGMLib.CoreLibrary;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static PCM.WordBoard;

namespace GDH
{
    /// <summary>WordBoardTextView의 튜토리얼용 복사본. 고정된 판을 보여 주고, 고른 단어를 알린다.</summary>
    [RequireComponent(typeof(TutorialWordBoard), typeof(TutorialBoardHelper))]
    public class TutorialBoardView : MonoBehaviour
    {
        private const int FontResolution = 64;
        private const float LabelGap = 0.55f;

        [SerializeField] private Font font;
        [SerializeField, Min(0.01f)] private float characterSize = 0.15f;
        [SerializeField, Min(1)] private int fontSize = 48;

        [Header("힌트")]
        [SerializeField] private Color hintColor = new(0.55f, 0.34f, 0f);
        [SerializeField, Min(0.1f)] private float hintBlinkSpeed = 1.5f;

        [Header("가림막")]
        [SerializeField] private Color coverColor = Color.black;
        [Tooltip("떨어지기 직전에 기울어지는 각도")]
        [SerializeField] private float coverTiltAngle = 20f;
        [SerializeField, Min(1f)] private float coverFallGravity = 98f;
        [SerializeField] private float shakeDuration = 0.25f;
        [SerializeField] private FeedbackPlayer impulseFeedback;

        [Header("벽")]
        [SerializeField] private Color wallColor = Color.black;
        [SerializeField, Min(0.01f)] private float wallCloseDuration = 0.2f;
        [Tooltip("벽이 닫힌 채로 멈춰 있는 시간")]
        [SerializeField, Min(0f)] private float wallHoldDuration = 0.5f;
        [SerializeField, Min(0.01f)] private float wallOpenDuration = 1.5f;

        private readonly List<TextMesh> _letters = new();
        private readonly List<SpriteRenderer> _hintCells = new();
        private TutorialWordBoard _board;
        private TutorialBoardHelper _helper;
        private SquareMaker _squareMaker;
        private TutorialCoverMaker _coverMaker;
        private TutorialWallMaker _wallMaker;
        private Transform _boardRoot;
        private TextMesh _conditionText;
        private TextMesh _resultLabel;
        private TextMesh _timeLabel;
        private string _answer;
        private bool _canSelect;
        private bool _dragging;
        private Vector2Int _startCell;

        public event Action<Cell> OnWordSelected;
        /// <summary>사전에 없는 글자를 이었을 때. 한 칸만 눌렀으면 true</summary>
        public event Action<bool> OnWordRejected;
        public event Action OnTimeEnded;

        private Vector2 CellSize => _board.BoardData.CellSize;
        private Vector2 HalfSize => new(_board.Columns * CellSize.x * 0.5f, _board.Rows * CellSize.y * 0.5f);

        private void Awake()
        {
            _board = GetComponent<TutorialWordBoard>();
            _helper = GetComponent<TutorialBoardHelper>();
            _squareMaker = new SquareMaker();
            _squareMaker.CreateSquareAssets();
            _coverMaker = new TutorialCoverMaker(_squareMaker, _board.BoardData, this);
            _wallMaker = new TutorialWallMaker(_squareMaker, GetComponentInChildren<GDHSoundPlayer>());
            _conditionText = CreateText("Condition Text");
            _resultLabel = CreateText("Word Result");
            _timeLabel = CreateText("Time Text");
            _timeLabel.anchor = TextAnchor.UpperLeft;
        }

        private void OnEnable()
        {
            _helper.OnTextChange += ChangeText;
            _helper.OnTimeChanged += ShowTime;
            _helper.OnBoardStarted += DropCover;
            _helper.OnBoardTimeEnded += HandleTimeEnded;
            _coverMaker.OnCoverDropped += StartTimer;
        }

        private void OnDisable()
        {
            _helper.OnTextChange -= ChangeText;
            _helper.OnTimeChanged -= ShowTime;
            _helper.OnBoardStarted -= DropCover;
            _helper.OnBoardTimeEnded -= HandleTimeEnded;
            _coverMaker.OnCoverDropped -= StartTimer;
        }

        public void ShowBoard(TutorialBoardSO board)
        {
            HideBoard();
            _board.Load(board);
            _answer = board.Answer;
            CreateBoard();

            float labelY = HalfSize.y + _board.BoardData.BorderWidth + LabelGap;
            _conditionText.transform.localPosition = new Vector3(0f, labelY, 0f);
            _conditionText.text = board.IsTimed ? "" : _board.Condition.ConditionString;
            _conditionText.gameObject.SetActive(true);
            _resultLabel.transform.localPosition = new Vector3(0f, -labelY, 0f);
            _timeLabel.transform.localPosition = new Vector3(HalfSize.x + CellSize.x * 0.5f, HalfSize.y, 0f);

            _canSelect = !board.IsTimed;
            if (board.IsTimed)
            {
                int letterOrder = _letters[0].GetComponent<MeshRenderer>().sortingOrder;
                _coverMaker.ShowCover(coverColor, _board.Columns, _board.Rows, letterOrder);
                // 기울어진 모서리가 막 공개된 조건 글자를 가리지 않게 한다.
                _conditionText.GetComponent<MeshRenderer>().sortingOrder = _coverMaker.SortingOrder + 1;
            }
            if (board.ShowAnswerAtStart) ShowHint();
        }

        /// <summary>가려진 판의 조건을 정하고 덮개를 떨어뜨린다. 시간 제한은 덮개가 떨어진 뒤에 시작된다.</summary>
        public void StartRound() => _helper.BoardStart(_board.Condition.ConditionString);

        public void ShowHint()
        {
            if (_hintCells.Count > 0 || !_board.TryFindWord(_answer, out Vector2Int start, out Vector2Int end)) return;

            foreach (Vector2Int cell in CellsBetween(start, end))
                _hintCells.Add(_boardRoot.GetChild(1 + cell.y * _board.Columns + cell.x).GetComponent<SpriteRenderer>());
        }

        public bool IsConditionMatched(string word) => _board.Condition.IsMatch(word);

        public void CompleteBoard()
        {
            StopSelecting();
            ClearHint();
            _helper.Stop();
            _helper.PlaySound("Success");
        }

        public IEnumerator PlayWalls(Action onClosed)
        {
            yield return _wallMaker.CloseAndOpen(Camera.main, wallColor, wallCloseDuration, wallHoldDuration,
                wallOpenDuration, () =>
                {
                    HideBoard();
                    onClosed?.Invoke();
                });
        }

        public void HideBoard()
        {
            StopSelecting();
            ClearHint();
            _helper.Stop();
            _coverMaker.HideCover();
            if (_boardRoot != null) Destroy(_boardRoot.gameObject);
            _boardRoot = null;
            _conditionText.gameObject.SetActive(false);
            _resultLabel.gameObject.SetActive(false);
            _timeLabel.gameObject.SetActive(false);
            foreach (TextMesh letter in _letters)
                letter.gameObject.SetActive(false);
        }

        private void Update()
        {
            BlinkHint();

            var mouse = Mouse.current;
            if (mouse == null || !_canSelect) return;

            bool onBoard = TryHit(mouse.position.ReadValue(), out Vector2Int cell);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _dragging = onBoard;
                _startCell = cell;
            }
            if (!_dragging) return;

            bool straight = onBoard && (_startCell.x == cell.x || _startCell.y == cell.y);
            if (mouse.leftButton.isPressed)
            {
                PaintSelection(straight, cell);
                return;
            }

            _dragging = false;
            PaintSelection(false, cell);
            if (straight) SelectWord(cell);
        }

        private void SelectWord(Vector2Int endCell)
        {
            bool selected = _board.SelectLine(_startCell, endCell, out Cell result);
            _resultLabel.gameObject.SetActive(selected);
            if (!selected)
            {
                OnWordRejected?.Invoke(_startCell == endCell);
                return;
            }

            _resultLabel.text = $"{result.Power:0.##}점";
            OnWordSelected?.Invoke(result);
        }

        private void HandleTimeEnded()
        {
            StopSelecting();
            _conditionText.text = "시간 끝 :(";
            OnTimeEnded?.Invoke();
        }

        private void StopSelecting()
        {
            if (_dragging) PaintSelection(false, _startCell);
            _dragging = false;
            _canSelect = false;
        }

        private void DropCover()
        {
            _coverMaker.DropCover(impulseFeedback, shakeDuration, coverTiltAngle, coverFallGravity);
            _canSelect = true;
        }

        // 덮개가 떨어지는 동안 이미 단어를 골랐다면 시간을 재지 않는다.
        private void StartTimer()
        {
            if (_canSelect) _helper.TimerStart();
        }

        private bool TryHit(Vector2 screenPoint, out Vector2Int cell)
        {
            cell = default;
            if (_coverMaker.IsCovering) return false;

            Camera camera = Camera.main;
            var plane = new Plane(transform.forward, transform.position);
            Ray ray = camera.ScreenPointToRay(screenPoint);
            if (!plane.Raycast(ray, out float distance)) return false;

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            cell.x = Mathf.FloorToInt((local.x + HalfSize.x) / CellSize.x);
            cell.y = Mathf.FloorToInt((HalfSize.y - local.y) / CellSize.y);
            return _board.IsInside(cell);
        }

        private void CreateBoard()
        {
            BoardDataSO data = _board.BoardData;
            _boardRoot = new GameObject("Board").transform;
            _boardRoot.SetParent(transform, false);
            _squareMaker.CreateSquare("Background", _boardRoot, Vector2.zero,
                HalfSize * 2f + Vector2.one * (data.BorderWidth * 2f), data.LineColor, data.SortingOrder);

            for (int row = 0; row < _board.Rows; row++)
                for (int column = 0; column < _board.Columns; column++)
                {
                    Vector2 position = new((column + 0.5f) * CellSize.x - HalfSize.x, HalfSize.y - (row + 0.5f) * CellSize.y);
                    _squareMaker.CreateSquare($"Cell ({column}, {row})", _boardRoot, position,
                        CellSize - Vector2.one * data.LineWidth, data.CellColor, data.SortingOrder + 1);

                    int index = row * _board.Columns + column;
                    if (index == _letters.Count) _letters.Add(CreateText("Letter"));
                    TextMesh letter = _letters[index];
                    letter.fontSize = FontResolution;
                    letter.characterSize = Mathf.Min(CellSize.x, CellSize.y) * 0.5f * 10f / FontResolution;
                    letter.text = _board.GetLetter(row, column);
                    letter.color = data.LetterColor;
                    letter.transform.localPosition = position;
                    letter.gameObject.SetActive(true);
                }
        }

        private void PaintSelection(bool visible, Vector2Int end)
        {
            BoardDataSO data = _board.BoardData;
            for (int i = 0; i < _board.Rows * _board.Columns; i++)
                _letters[i].color = data.LetterColor;
            if (!visible) return;

            foreach (Vector2Int cell in CellsBetween(_startCell, end))
                _letters[cell.y * _board.Columns + cell.x].color = data.SelectedColor;
        }

        private static IEnumerable<Vector2Int> CellsBetween(Vector2Int start, Vector2Int end)
        {
            for (int y = Mathf.Min(start.y, end.y); y <= Mathf.Max(start.y, end.y); y++)
                for (int x = Mathf.Min(start.x, end.x); x <= Mathf.Max(start.x, end.x); x++)
                    yield return new Vector2Int(x, y);
        }

        private void BlinkHint()
        {
            float strength = 0.5f - 0.5f * Mathf.Cos(Time.time * hintBlinkSpeed * Mathf.PI * 2f);
            foreach (SpriteRenderer cell in _hintCells)
                cell.color = Color.Lerp(_board.BoardData.CellColor, hintColor, strength);
        }

        private void ClearHint()
        {
            foreach (SpriteRenderer cell in _hintCells)
                cell.color = _board.BoardData.CellColor;
            _hintCells.Clear();
        }

        private void ChangeText(string text) => _conditionText.text = text;

        private void ShowTime(float remainingTime)
        {
            _timeLabel.text = (Mathf.Ceil(remainingTime * 10f) / 10f).ToString("0.0");
            _timeLabel.gameObject.SetActive(true);
        }

        private TextMesh CreateText(string objectName)
        {
            GameObject label = new(objectName, typeof(MeshRenderer));
            label.transform.SetParent(transform, false);
            label.SetActive(false);

            TextMesh text = label.AddComponent<TextMesh>();
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = characterSize;
            text.fontSize = fontSize;
            text.color = _board.BoardData.LetterColor;
            text.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return text;
        }
    }
}
