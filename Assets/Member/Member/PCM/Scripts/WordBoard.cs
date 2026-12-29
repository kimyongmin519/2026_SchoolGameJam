using GDH;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace PCM
{
    public sealed class WordBoard : MonoBehaviour
    {
        public enum Rule { Contains, StartsWithInitial, ExactLength, HasFinal, NoFinal, StrokeCountPower }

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
        [SerializeField] private Rule rule;
        [SerializeField, Min(1)] private int requiredLength = 2;
        [SerializeField] private string requiredText = "ㅅ";
        [SerializeField, Min(0f)] private float bonusMultiplier = 2f;
        [SerializeField] private UnityEvent<string, float> wordSelected = new();

        private WordDictionary _wordDict;
        private string[,] board = new string[0, 0];
        private string _conditionString;
        private readonly Dictionary<string, Word> playable = new(StringComparer.Ordinal);
        private readonly HashSet<string> previousWords = new(StringComparer.Ordinal);
        [SerializeField, Min(0f)] private float unlistedBasePower = 10f;

        private const string FallbackLetters = "가나다라마바사아자차카타파하";

        public int Rows => board.GetLength(0);
        public int Columns => board.GetLength(1);
        public Rule ActiveRule => rule;
        public int RequiredLength => requiredLength;
        public string RequiredText => requiredText;
        public string ConditionString => _conditionString;
        public Operation ActiveOperation { get; private set; }
        public float Operand => bonusMultiplier;
        public float BonusMultiplier => ActiveOperation == Operation.Multiply ? Operand : 1f;
        public event Action BoardChanged;

        private void Start()
        {
            if (Rows == 0) Rebuild();
            if (_wordDict == null)
                _wordDict = new WordDictionary();
        }

        public void SetSize(int rowCount, int columnCount)
        {
            rows = Mathf.Max(1, rowCount);
            columns = Mathf.Max(1, columnCount);
            Rebuild();
        }

        public void Rebuild()
        {
            DrawRule();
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


        private void DrawRule()
        {
            if (rulePool == null) return;

            WordBoardRule chosen = null;
            int validCount = 0;
            foreach (WordBoardRule candidate in rulePool)
            {
                if (candidate == null) continue;
                if (UnityEngine.Random.Range(0, ++validCount) == 0)
                    chosen = candidate;
            }

            if (chosen == null)
            {
                Debug.Log("[WordBoard] Rule Pool에 조건 에셋이 없어 현재 규칙을 유지합니다.", this);
                return;
            }

            var operation = WordBoardRuleValues.Pick(WordBoardRuleValues.Operations);
            ApplyRule(chosen.Rule, WordBoardRuleValues.DrawText(chosen.Rule),
                WordBoardRuleValues.Pick(WordBoardRuleValues.Operands),
                WordBoardRuleValues.Pick(WordBoardRuleValues.Lengths), operation);

            string condition = ActiveRule switch
            {
                Rule.Contains => $"'{RequiredText}' 포함",
                Rule.StartsWithInitial => $"첫 글자 초성 '{RequiredText}'",
                Rule.ExactLength => $"{RequiredLength}글자",
                Rule.HasFinal => "마지막 글자에 받침 있음",
                Rule.NoFinal => "마지막 글자에 받침 없음",
                Rule.StrokeCountPower => "한글 획수 기준",
                _ => ActiveRule.ToString()
            };
            string symbol = ActiveOperation switch
            {
                Operation.Add => "+",
                Operation.Subtract => "-",
                Operation.Divide => "÷",
                _ => "×"
            };
            _conditionString = condition + ": " + $"{symbol}{Operand}";
            Debug.Log($"[WordBoard] {chosen.name} | {condition} | 위력 {symbol}{Operand}", this);
        }

        public void SetCondition(string contains, float multiplier)
        {
            SetRule(Rule.Contains, contains, multiplier);
        }

        public void SetRule(Rule nextRule, string contains, float multiplier, int length = 2)
        {
            ApplyRule(nextRule, contains, multiplier, length);
            BoardChanged?.Invoke();
        }

        private void ApplyRule(Rule nextRule, string contains, float multiplier, int length, Operation operation = Operation.Multiply)
        {
            ActiveOperation = operation;
            rule = nextRule;
            requiredLength = Mathf.Max(1, length);
            requiredText = (contains ?? "").Trim().Normalize();
            bonusMultiplier = Mathf.Max(0f, multiplier);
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
            result = Evaluate(word);
            wordSelected.Invoke(word.text, result.Power);
            return true;
        }


        private Cell Evaluate(Word word)
        {
            string value = word.text.Normalize();
            string condition = (requiredText ?? "").Trim().Normalize();
            if (rule == Rule.StrokeCountPower)
                return new Cell(word, BonusMultiplier, ApplyOperation(CountHangulStrokes(value)));

            bool matches = rule switch
            {
                Rule.Contains => MatchesText(value, condition),
                Rule.StartsWithInitial => condition.Length == 1 && value.Length > 0 &&
                    value[0] >= '가' && value[0] <= '힣' &&
                    Initials[(value[0] - '가') / 588] == condition[0],
                Rule.ExactLength => new System.Globalization.StringInfo(value).LengthInTextElements == requiredLength,
                Rule.HasFinal => HasLastFinal(value, true),
                Rule.NoFinal => HasLastFinal(value, false),
                _ => false
            };
            return new Cell(word, matches ? BonusMultiplier : 1f,
                matches ? ApplyOperation(word.basePower) : word.basePower);
        }

        private float ApplyOperation(float power)
        {
            return ActiveOperation switch
            {
                Operation.Add => power + Operand,
                Operation.Subtract => Mathf.Max(0f, power - Operand),
                Operation.Divide => power / Operand,
                _ => power * Operand
            };
        }

        private const string Initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        private const string Vowels = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        private static readonly string[] Finals =
        {
            "", "ㄱ", "ㄲ", "ㄳㄱㅅ", "ㄴ", "ㄵㄴㅈ", "ㄶㄴㅎ", "ㄷ", "ㄹ", "ㄺㄹㄱ",
            "ㄻㄹㅁ", "ㄼㄹㅂ", "ㄽㄹㅅ", "ㄾㄹㅌ", "ㄿㄹㅍ", "ㅀㄹㅎ", "ㅁ", "ㅂ",
            "ㅄㅂㅅ", "ㅅ", "ㅆ", "ㅇ", "ㅈ", "ㅊ", "ㅋ", "ㅌ", "ㅍ", "ㅎ"
        };
        private static readonly int[] InitialStrokes = { 1, 2, 1, 2, 4, 3, 3, 4, 8, 2, 4, 1, 3, 6, 4, 2, 3, 4, 3 };
        private static readonly int[] VowelStrokes = { 2, 3, 3, 4, 2, 3, 3, 4, 2, 4, 5, 3, 3, 2, 4, 5, 3, 3, 1, 2, 1 };

        private static bool MatchesText(string word, string condition)
        {
            if (condition.Length == 0) return false;
            if (word.IndexOf(condition, StringComparison.Ordinal) >= 0) return true;
            if (condition.Length != 1) return false;

            char target = condition[0];
            foreach (char letter in word)
            {
                int syllable = letter - '가';
                if (syllable < 0 || syllable > '힣' - '가') continue;
                if (Initials[syllable / 588] == target || Vowels[syllable / 28 % 21] == target ||
                    Finals[syllable % 28].IndexOf(target) >= 0)
                    return true;
            }
            return false;
        }

        private static bool HasLastFinal(string word, bool hasFinal)
        {
            if (word.Length == 0) return false;
            char last = word[word.Length - 1];
            return last >= '가' && last <= '힣' && ((last - '가') % 28 != 0) == hasFinal;
        }

        private static int CountHangulStrokes(string word)
        {
            int total = 0;
            foreach (char letter in word)
            {
                int syllable = letter - '가';
                if (syllable < 0 || syllable > '힣' - '가') continue;
                total += InitialStrokes[syllable / 588] + VowelStrokes[syllable / 28 % 21];

                string final = Finals[syllable % 28];
                // Compound finals list the combined symbol first, followed by its components.
                for (int i = final.Length == 3 ? 1 : 0; i < final.Length; i++)
                    total += InitialStrokes[Initials.IndexOf(final[i])];
            }
            return total;
        }
    }
}