using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PCM
{
    [RequireComponent(typeof(WordBoard))]
    public sealed class WordBoardTextView : MonoBehaviour
    {
        [SerializeField] private TextMesh textPrefab;
        [SerializeField] private Font font;
        [SerializeField] private Vector2 cellSpacing = new Vector2(2f, 1f);
        [SerializeField, Min(0.01f)] private float characterSize = 0.15f;
        [SerializeField, Min(1)] private int fontSize = 48;

        private readonly List<TextMesh> pool = new();
        private WordBoard board;
        private Font runtimeFont;
        private TextMesh resultLabel;
        private bool dragging;
        private Vector2Int startCell;

        private void Awake()
        {
            board = GetComponent<WordBoard>();
        }

        private void OnEnable()
        {
            board.BoardChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            board.BoardChanged -= Refresh;
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            foreach (TextMesh item in pool)
                item.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (runtimeFont != null) Destroy(runtimeFont);
        }

        private void Refresh()
        {
            dragging = false;
            if (resultLabel != null) resultLabel.gameObject.SetActive(false);
            int used = 0;
            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    if (!board.TryGetLetter(row, column, out string letter)) continue;

                    if (used == pool.Count) pool.Add(CreateText());
                    TextMesh item = pool[used++];
                    item.transform.localPosition = new Vector3(
                        (column - (board.Columns - 1) * 0.5f) * cellSpacing.x,
                        ((board.Rows - 1) * 0.5f - row) * cellSpacing.y,
                        0f);
                    item.text = letter;
                    item.color = Color.white;
                    item.gameObject.SetActive(true);
                }
            }

            for (int i = used; i < pool.Count; i++)
                pool[i].gameObject.SetActive(false);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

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
                if (straight && board.SelectLine(startCell, cell, out WordBoard.Cell result))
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
            cell.x = Mathf.FloorToInt(local.x / cellSpacing.x + board.Columns * 0.5f);
            cell.y = Mathf.FloorToInt(-local.y / cellSpacing.y + board.Rows * 0.5f);
            return board.TryGetLetter(cell.y, cell.x, out _);
        }

        private void PaintSelection(bool visible, Vector2Int end)
        {
            for (int row = 0; row < board.Rows; row++)
            for (int column = 0; column < board.Columns; column++)
            {
                bool inside = visible &&
                    column >= Mathf.Min(startCell.x, end.x) && column <= Mathf.Max(startCell.x, end.x) &&
                    row >= Mathf.Min(startCell.y, end.y) && row <= Mathf.Max(startCell.y, end.y);
                pool[row * board.Columns + column].color = inside ? Color.yellow : Color.white;
            }
        }

        private void ShowResult(string message)
        {
            if (resultLabel == null)
            {
                resultLabel = CreateText();
                resultLabel.name = "Word Result";
                resultLabel.color = Color.white;
            }
            resultLabel.transform.localPosition =
                new Vector3(0f, -(board.Rows + 1) * 0.5f * cellSpacing.y, 0f);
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
    }
}
