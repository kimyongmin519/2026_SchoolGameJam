using GDH;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PCM
{
    public sealed class WordBoard : MonoBehaviour
    {
        public enum Rule { Contains, StartsWithInitial, ExactLength, HasFinal, NoFinal, StrokeCountPower, EndsWithInitial, AllHaveFinal }

        public enum Operation { Multiply, Add, Subtract, Divide }

        [Serializable]
        public struct Word
        {
            public string text;
            [Min(0f)] public float basePower;
        }

        public readonly struct Cell
        {
            public readonly Word Word;
            public readonly float Multiplier;
            public readonly float Power;

            internal Cell(Word word, float multiplier, float power)
            {
                Word = word;
                Multiplier = multiplier;
                Power = power;
            }
        }
        [field: SerializeField] public BoardDataSO BoardData { get; private set; }

        [SerializeField, Min(1)] private int rows = 3;
        [SerializeField, Min(1)] private int columns = 3;
        [SerializeField] private Word[] words = Array.Empty<Word>();
        [SerializeField] private WordBoardRule[] rulePool = Array.Empty<WordBoardRule>();
        [SerializeField] private UnityEvent<string, float> wordSelected = new();

        private WordDictionary _wordDict;
        private string[,] board = new string[0, 0];
        private readonly Dictionary<string, Word> playable = new(StringComparer.Ordinal);
        private readonly HashSet<string> previousWords = new(StringComparer.Ordinal);
        [SerializeField, Min(0f)] private float unlistedBasePower = 10f;

        private const string FallbackLetters = "가나다라마바사아자차카타파하";
        public int Rows => board.GetLength(0);
        public int Columns => board.GetLength(1);
        public event Action BoardChanged;
        public UnityEvent<string, float> WordSelected => wordSelected;

        private void Start()
        {
            if (Rows == 0) Rebuild();
        }

        public void SetSize(int rowCount, int columnCount)
        {
            rows = Mathf.Max(1, rowCount);
            columns = Mathf.Max(1, columnCount);
            Rebuild();
        }

        public void Rebuild()
        {
            _wordDict ??= new WordDictionary();
            board = new string[Mathf.Max(1, rows), Mathf.Max(1, columns)];
            var candidates = new List<Word>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Word entry in words)
            {
                if (string.IsNullOrWhiteSpace(entry.text)) continue;

                Word word = entry;
                word.text = word.text.Trim().Normalize();
                if (seen.Add(word.text)) candidates.Add(word);
            }

            AddDictionaryWords(candidates, seen);

            for (int i = 0; i < candidates.Count; i++)
            {
                int next = UnityEngine.Random.Range(i, candidates.Count);
                (candidates[i], candidates[next]) = (candidates[next], candidates[i]);
            }

            playable.Clear();
            var placed = new HashSet<string>(StringComparer.Ordinal);
            var letters = new List<string>();
            foreach (Word word in candidates)
            {
                playable.Add(word.text, word);
                letters.AddRange(SplitLetters(word.text));
            }

            // Prefer words that were absent from the preceding board.
            foreach (Word word in candidates)
                if (!previousWords.Contains(word.text) && TryPlace(word.text)) placed.Add(word.text);
            foreach (Word word in candidates)
                if (previousWords.Contains(word.text) && TryPlace(word.text)) placed.Add(word.text);

            previousWords.Clear();
            previousWords.UnionWith(placed);
            if (letters.Count == 0) letters.AddRange(SplitLetters(FallbackLetters));
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                    board[row, column] ??= letters[UnityEngine.Random.Range(0, letters.Count)];

            var validPlacedWords = new List<string>();
            foreach (string word in placed)
                if (_wordDict.IsValidWord(word)) validPlacedWords.Add(word);
            WordConditionHandler.DrawRule(rulePool, validPlacedWords);
            BoardChanged?.Invoke();
        }

        private static string[] dictionaryWords;

        private void AddDictionaryWords(List<Word> candidates, HashSet<string> seen)
        {
            if (dictionaryWords == null)
            {
                TextAsset source = Resources.Load<TextAsset>("PCM/WordBoard/KoreanHeadwords");
                dictionaryWords = source == null
                    ? Array.Empty<string>()
                    : source.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }

            int maxLength = Mathf.Max(Rows, Columns);
            int count = dictionaryWords.Length;
            int start = count == 0 ? 0 : UnityEngine.Random.Range(0, count);
            const int candidatesPerBoard = 128;
            int added = 0;
            // Random starting point in a pre-shuffled list keeps work per board small.
            for (int offset = 0; offset < count && added < candidatesPerBoard; offset++)
            {
                string word = dictionaryWords[(start + offset) % count];
                if (word.Length > maxLength || !seen.Add(word)) continue;
                candidates.Add(new Word { text = word, basePower = unlistedBasePower });
                added++;
            }
        }


        private static string[] SplitLetters(string value)
        {
            var letters = new List<string>();
            var elements = System.Globalization.StringInfo.GetTextElementEnumerator(value);
            while (elements.MoveNext()) letters.Add(elements.GetTextElement());
            return letters.ToArray();
        }

        private bool TryPlace(string word)
        {
            string[] letters = SplitLetters(word);
            var starts = new List<(int row, int column, int dy, int dx)>();
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    if (CanPlace(row, column, 0, 1, letters.Length)) starts.Add((row, column, 0, 1));
                    if (letters.Length > 1 && CanPlace(row, column, 1, 0, letters.Length))
                        starts.Add((row, column, 1, 0));
                }

            if (starts.Count == 0) return false;
            var start = starts[UnityEngine.Random.Range(0, starts.Count)];
            for (int i = 0; i < letters.Length; i++)
                board[start.row + i * start.dy, start.column + i * start.dx] = letters[i];
            return true;
        }

        private bool CanPlace(int row, int column, int dy, int dx, int length)
        {
            if (row + (length - 1) * dy >= Rows || column + (length - 1) * dx >= Columns)
                return false;
            for (int i = 0; i < length; i++)
                if (board[row + i * dy, column + i * dx] != null) return false;
            return true;
        }

        public bool TryGetLetter(int row, int column, out string letter)
        {
            letter = null;
            if (row < 0 || row >= Rows || column < 0 || column >= Columns) return false;
            letter = board[row, column];
            return letter != null;
        }

        public bool SelectLine(Vector2Int start, Vector2Int end) => SelectLine(start, end, out _);

        public bool SelectLine(Vector2Int start, Vector2Int end, out Cell result)
        {
            result = default;
            if (start.x != end.x && start.y != end.y) return false;
            if (!TryGetLetter(start.y, start.x, out _) || !TryGetLetter(end.y, end.x, out _))
                return false;

            int dx = Math.Sign(end.x - start.x);
            int dy = Math.Sign(end.y - start.y);
            int count = Math.Max(Math.Abs(end.x - start.x), Math.Abs(end.y - start.y)) + 1;
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < count; i++) text.Append(board[start.y + i * dy, start.x + i * dx]);
            string selectedText = text.ToString();

            if (!_wordDict.IsValidWord(selectedText))                    // <--------- Real word chcek
                return false;
            if (!playable.TryGetValue(selectedText, out Word word))
                word = new Word { text = selectedText, basePower = unlistedBasePower };
            result = WordConditionHandler.Evaluate(word);
            wordSelected.Invoke(word.text, result.Power);
            return true;
        }
    }
}