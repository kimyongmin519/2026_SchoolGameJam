using PCM;
using System;
using System.Collections.Generic;
using UnityEngine;
using static PCM.WordBoard;

public static class WordConditionHandler
{
    public static Rule ActiveRule => rule;
    public static Operation ActiveOperation { get; private set; }
    public static float BonusMultiplier => ActiveOperation == Operation.Multiply ? Operand : 1f;
    public static float Operand => operand;
    public static string ConditionString { get; private set; }

    private const int StrokeThreshold = 12;
    private const float RareOperationOperand = 1.5f;
    private static Rule rule;
    private static float operand;
    private static string requiredText;
    private static int requiredLength;

    public static void DrawRule(WordBoardRule[] pool, IReadOnlyList<string> placedWords)
    {
        ApplyRule(Rule.Contains, "", 1f, 1);
        ConditionString = "기본 위력";
        if (pool == null || placedWords.Count == 0) return;

        int operationRoll = UnityEngine.Random.Range(0, 100);
        Operation operation = operationRoll switch
        {
            < 55 => Operation.Add,
            < 80 => Operation.Subtract,
            < 92 => Operation.Multiply,
            _ => Operation.Divide
        };

        var lengths = new HashSet<int>();
        foreach (string word in placedWords)
            lengths.Add(new System.Globalization.StringInfo(word).LengthInTextElements);

        int eligibleRules = 0;
        foreach (WordBoardRule asset in pool)
        {
            if (asset == null) continue;

            int eligibleOptions = 0;
            var selected = (text: "", length: 1, matches: 0);

            void Consider(string text, int length)
            {
                int matches = 0;
                foreach (string word in placedWords)
                    if (MatchesRule(asset.Rule, word, text, length)) matches++;

                if (matches > 0 && UnityEngine.Random.Range(0, ++eligibleOptions) == 0)
                    selected = (text, length, matches);
            }

            switch (asset.Rule)
            {
                case Rule.Contains:
                    foreach (char letter in Initials + Vowels)
                        Consider(letter.ToString(), 1);
                    break;
                case Rule.StartsWithInitial:
                case Rule.EndsWithInitial:
                    foreach (char letter in Initials)
                        Consider(letter.ToString(), 1);
                    break;
                case Rule.ExactLength:
                    foreach (int length in lengths)
                        Consider("", length);
                    break;
                default:
                    Consider("", 1);
                    break;
            }

            if (eligibleOptions == 0 || UnityEngine.Random.Range(0, ++eligibleRules) != 0)
                continue;

            float rarity = placedWords.Count == 1
                ? 0f
                : (float)(placedWords.Count - selected.matches) / (placedWords.Count - 1);
            int reward = Mathf.RoundToInt(Mathf.Lerp(asset.MinimumBonus, asset.MaximumBonus, rarity));
            float amount = operation is Operation.Multiply or Operation.Divide
                ? RareOperationOperand
                : reward;
            ApplyRule(asset.Rule, selected.text, amount, selected.length, operation);
        }

        if (eligibleRules == 0) return;
        string condition = rule switch
        {
            Rule.Contains => $"'{requiredText}' 포함",
            Rule.StartsWithInitial => $"첫 글자 초성 '{requiredText}'",
            Rule.EndsWithInitial => $"마지막 글자 초성 '{requiredText}'",
            Rule.ExactLength => $"{requiredLength}글자",
            Rule.HasFinal => "마지막 글자에 받침 있음",
            Rule.NoFinal => "마지막 글자에 받침 없음",
            Rule.AllHaveFinal => "두 글자 이상, 모든 글자에 받침 있음",
            Rule.StrokeCountPower => $"한글 획수 합 {StrokeThreshold}획 이상",
            _ => rule.ToString()
        };
        string symbol = ActiveOperation switch
        {
            Operation.Add => "+",
            Operation.Subtract => "-",
            Operation.Multiply => "×",
            Operation.Divide => "÷",
            _ => ""
        };
        ConditionString = $"{condition} ({symbol}{Operand:0.##})";
    }

    public static void SetCondition(string contains, float multiplier)
    {
        SetRule(Rule.Contains, contains, multiplier);
    }

    public static void SetRule(Rule nextRule, string contains, float multiplier, int length = 2)
    {
        ApplyRule(nextRule, contains, multiplier, length);
    }

    private static void ApplyRule(Rule nextRule, string contains, float multiplier, int length, Operation operation = Operation.Multiply)
    {
        ActiveOperation = operation;
        rule = nextRule;
        requiredLength = Mathf.Max(1, length);
        requiredText = (contains ?? "").Trim().Normalize();
        operand = Mathf.Max(0f, multiplier);
    }

    public static Cell Evaluate(string text, float power)
    {
        Word word;
        word.text = text;
        word.basePower = power;
        return Evaluate(word);
    }

    public static Cell Evaluate(Word word)
    {
        bool matches = MatchesRule(rule, word.text.Normalize(), requiredText ?? "", requiredLength);
        float power = word.basePower;
        if (matches)
        {
            power = ActiveOperation switch
            {
                Operation.Add => power + Operand,
                Operation.Subtract => Mathf.Max(0f, power - Operand),
                Operation.Multiply => power * Operand,
                Operation.Divide => power / Operand,
                _ => power
            };
        }
        return new Cell(word, matches ? BonusMultiplier : 1f, power);
    }

    private static bool MatchesRule(Rule rule, string value, string text, int length)
    {
        return rule switch
        {
            Rule.Contains => MatchesText(value, text),
            Rule.StartsWithInitial => value.Length > 0 && HasInitial(value[0], text),
            Rule.EndsWithInitial => value.Length > 0 && HasInitial(value[value.Length - 1], text),
            Rule.ExactLength => new System.Globalization.StringInfo(value).LengthInTextElements == length,
            Rule.HasFinal => value.Length > 0 && HasFinal(value[value.Length - 1], true),
            Rule.NoFinal => value.Length > 0 && HasFinal(value[value.Length - 1], false),
            Rule.AllHaveFinal => value.Length >= 2 && Array.TrueForAll(value.ToCharArray(), letter => HasFinal(letter, true)),
            Rule.StrokeCountPower => CountHangulStrokes(value) >= StrokeThreshold,
            _ => false
        };
    }

    private static bool HasInitial(char letter, string text) =>
        text.Length == 1 && letter >= '가' && letter <= '힣' &&
        Initials[(letter - '가') / 588] == text[0];

    private static bool HasFinal(char letter, bool hasFinal) =>
        letter >= '가' && letter <= '힣' && ((letter - '가') % 28 != 0) == hasFinal;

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
