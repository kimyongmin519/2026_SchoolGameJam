using System;
using UnityEngine;
using static PCM.WordBoard;

namespace GDH
{
    /// <summary>WordConditionHandler의 튜토리얼용 복사본. 조건을 뽑지 않고 TutorialBoardSO에 적힌 것을 쓴다.</summary>
    public class TutorialConditionHandler
    {
        private readonly bool _hasCondition;
        private readonly Rule _rule;
        private readonly Operation _operation;
        private readonly float _operand;
        private readonly string _requiredText;
        private readonly int _requiredLength;

        public string ConditionString { get; }

        public TutorialConditionHandler(TutorialBoardSO board)
        {
            _hasCondition = board.HasCondition;
            _rule = board.Rule;
            _operation = board.Operation;
            _operand = Mathf.Max(0f, board.Operand);
            _requiredText = (board.RequiredText ?? "").Trim().Normalize();
            _requiredLength = Mathf.Max(1, board.RequiredLength);
            ConditionString = _hasCondition ? CreateConditionString() : "";
        }

        private string CreateConditionString()
        {
            string condition = _rule switch
            {
                Rule.Contains => $"'{_requiredText}' 포함",
                Rule.StartsWithInitial => $"첫 글자 초성 '{_requiredText}'",
                Rule.ExactLength => $"{_requiredLength}글자",
                Rule.HasFinal => "마지막 글자에 받침 있음",
                Rule.NoFinal => "마지막 글자에 받침 없음",
                Rule.StrokeCountPower => "한글 획수 기준",
                _ => _rule.ToString()
            };
            string symbol = _operation switch
            {
                Operation.Add => "+",
                Operation.Subtract => "-",
                Operation.Divide => "÷",
                _ => "×"
            };
            return $"{condition}: {symbol}{_operand}";
        }

        public bool IsMatch(string text)
        {
            if (!_hasCondition) return false;

            string value = text.Normalize();
            return _rule switch
            {
                Rule.Contains => MatchesText(value, _requiredText),
                Rule.StartsWithInitial => _requiredText.Length == 1 && value.Length > 0 &&
                    value[0] >= '가' && value[0] <= '힣' &&
                    Initials[(value[0] - '가') / 588] == _requiredText[0],
                Rule.ExactLength => new System.Globalization.StringInfo(value).LengthInTextElements == _requiredLength,
                Rule.HasFinal => HasLastFinal(value, true),
                Rule.NoFinal => HasLastFinal(value, false),
                Rule.StrokeCountPower => true,
                _ => false
            };
        }

        public Cell Evaluate(Word word)
        {
            if (!IsMatch(word.text)) return new Cell(word, 1f, word.basePower);

            float power = _rule == Rule.StrokeCountPower ? CountHangulStrokes(word.text.Normalize()) : word.basePower;
            return new Cell(word, _operation == Operation.Multiply ? _operand : 1f, ApplyOperation(power));
        }

        private float ApplyOperation(float power)
        {
            return _operation switch
            {
                Operation.Add => power + _operand,
                Operation.Subtract => Mathf.Max(0f, power - _operand),
                Operation.Divide => power / _operand,
                _ => power * _operand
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

                // 겹받침은 합쳐진 글자 뒤에 낱글자가 이어지므로 낱글자의 획만 센다.
                string final = Finals[syllable % 28];
                for (int i = final.Length == 3 ? 1 : 0; i < final.Length; i++)
                    total += InitialStrokes[Initials.IndexOf(final[i])];
            }
            return total;
        }
    }
}
