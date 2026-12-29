using System;
using UnityEngine;
using static PCM.WordBoard;

namespace GDH
{
    /// <summary>WordBoard의 튜토리얼용 복사본. 글자를 섞지 않고 TutorialBoardSO에 적힌 그대로 놓는다.</summary>
    public class TutorialWordBoard : MonoBehaviour
    {
        [field: SerializeField] public BoardDataSO BoardData { get; private set; }
        [SerializeField, Min(0f)] private float basePower = 10f;

        private WordDictionary _wordDict;
        private string[] _lines = Array.Empty<string>();

        public TutorialConditionHandler Condition { get; private set; }
        public int Rows => _lines.Length;
        public int Columns => _lines.Length == 0 ? 0 : _lines[0].Length;

        public void Load(TutorialBoardSO board)
        {
            Condition = new TutorialConditionHandler(board);
            _lines = board.Letters.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        public bool IsInside(Vector2Int cell) => cell.x >= 0 && cell.x < Columns && cell.y >= 0 && cell.y < Rows;

        public string GetLetter(int row, int column) => _lines[row][column].ToString();

        public bool SelectLine(Vector2Int start, Vector2Int end, out Cell result)
        {
            result = default;
            if (!IsInside(start) || !IsInside(end) || (start.x != end.x && start.y != end.y)) return false;

            string selectedText = ReadLine(start, end);
            _wordDict ??= new WordDictionary();
            if (!_wordDict.IsValidWord(selectedText)) return false;

            result = Condition.Evaluate(new Word { text = selectedText, basePower = basePower });
            return true;
        }

        public bool TryFindWord(string word, out Vector2Int start, out Vector2Int end)
        {
            start = end = default;
            if (string.IsNullOrEmpty(word)) return false;

            Vector2Int[] directions = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };
            foreach (Vector2Int direction in directions)
                for (int row = 0; row < Rows; row++)
                    for (int column = 0; column < Columns; column++)
                    {
                        start = new Vector2Int(column, row);
                        end = start + direction * (word.Length - 1);
                        if (IsInside(end) && ReadLine(start, end) == word) return true;
                    }
            return false;
        }

        private string ReadLine(Vector2Int start, Vector2Int end)
        {
            int dx = Math.Sign(end.x - start.x);
            int dy = Math.Sign(end.y - start.y);
            int count = Math.Max(Math.Abs(end.x - start.x), Math.Abs(end.y - start.y)) + 1;
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++) text.Append(_lines[start.y + i * dy][start.x + i * dx]);
            return text.ToString();
        }
    }
}
