using PCM;
using System;
using UnityEngine;
using static PCM.WordBoard;

public static class WordConditionHandler
{
    public static Rule ActiveRule => rule;
    public static Operation ActiveOperation { get; private set; }
    public static float BonusMultiplier => ActiveOperation == Operation.Multiply ? Operand : 1f;
    public static float Operand => bonusMultiplier;
    public static string ConditionString { get; private set; }

    private static WordBoardRule[] rulePool = Array.Empty<WordBoardRule>();

    private static Rule rule;

    private static float bonusMultiplier;
    private static string requiredText;
    private static int requiredLength;

    public static void SetRulePool(WordBoardRule[] pool)
    {
        rulePool = pool;
    }
    public static void DrawRule()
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
            Debug.Log("[WordBoard] Rule Pool¿¡ Á¶°Ç ¿¡¼ÂÀÌ ¾ø¾î ÇöÀç ±ÔÄ¢À» À¯ÁöÇÕ´Ï´Ù.");
            return;
        }

        var operation = WordBoardRuleValues.Pick(WordBoardRuleValues.Operations);
        ApplyRule(chosen.Rule, WordBoardRuleValues.DrawText(chosen.Rule),
            WordBoardRuleValues.Pick(WordBoardRuleValues.Operands),
            WordBoardRuleValues.Pick(WordBoardRuleValues.Lengths), operation);

        string condition = ActiveRule switch
        {
            Rule.Contains => $"'{requiredText}' Æ÷ÇÔ",
            Rule.StartsWithInitial => $"Ã¹ ±ÛÀÚ ÃÊ¼º '{requiredText}'",
            Rule.ExactLength => $"{requiredLength}±ÛÀÚ",
            Rule.HasFinal => "¸¶Áö¸· ±ÛÀÚ¿¡ ¹ÞÄ§ ÀÖÀ½",
            Rule.NoFinal => "¸¶Áö¸· ±ÛÀÚ¿¡ ¹ÞÄ§ ¾øÀ½",
            Rule.StrokeCountPower => "ÇÑ±Û È¹¼ö ±âÁØ",
            _ => ActiveRule.ToString()
        };
        string symbol = ActiveOperation switch
        {
            Operation.Add => "+",
            Operation.Subtract => "-",
            Operation.Divide => "¡À",
            _ => "¡¿"
        };
        ConditionString = condition + ": " + $"{symbol}{Operand}";
        Debug.Log($"[WordBoard] {chosen.name} | {condition} | À§·Â {symbol}{Operand}");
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
        bonusMultiplier = Mathf.Max(0f, multiplier);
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
        string value = word.text.Normalize();
        string condition = (requiredText ?? "").Trim().Normalize();
        if (rule == Rule.StrokeCountPower)
            return new Cell(word, BonusMultiplier, ApplyOperation(CountHangulStrokes(value)));

        bool matches = rule switch
        {
            Rule.Contains => MatchesText(value, condition),
            Rule.StartsWithInitial => condition.Length == 1 && value.Length > 0 &&
                value[0] >= '°¡' && value[0] <= 'ÆR' &&
                Initials[(value[0] - '°¡') / 588] == condition[0],
            Rule.ExactLength => new System.Globalization.StringInfo(value).LengthInTextElements == requiredLength,
            Rule.HasFinal => HasLastFinal(value, true),
            Rule.NoFinal => HasLastFinal(value, false),
            _ => false
        };
        return new Cell(word, matches ? BonusMultiplier : 1f,
            matches ? ApplyOperation(word.basePower) : word.basePower);
    }
    private static float ApplyOperation(float power)
    {
        return ActiveOperation switch
        {
            Operation.Add => power + Operand,
            Operation.Subtract => Mathf.Max(0f, power - Operand),
            Operation.Divide => power / Operand,
            _ => power * Operand
        };
    }

    private const string Initials = "¤¡¤¢¤¤¤§¤¨¤©¤±¤²¤³¤µ¤¶¤·¤¸¤¹¤º¤»¤¼¤½¤¾";
    private const string Vowels = "¤¿¤À¤Á¤Â¤Ã¤Ä¤Å¤Æ¤Ç¤È¤É¤Ê¤Ë¤Ì¤Í¤Î¤Ï¤Ð¤Ñ¤Ò¤Ó";
    private static readonly string[] Finals =
    {
            "", "¤¡", "¤¢", "¤£¤¡¤µ", "¤¤", "¤¥¤¤¤¸", "¤¦¤¤¤¾", "¤§", "¤©", "¤ª¤©¤¡",
            "¤«¤©¤±", "¤¬¤©¤²", "¤­¤©¤µ", "¤®¤©¤¼", "¤¯¤©¤½", "¤°¤©¤¾", "¤±", "¤²",
            "¤´¤²¤µ", "¤µ", "¤¶", "¤·", "¤¸", "¤º", "¤»", "¤¼", "¤½", "¤¾"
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
            int syllable = letter - '°¡';
            if (syllable < 0 || syllable > 'ÆR' - '°¡') continue;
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
        return last >= '°¡' && last <= 'ÆR' && ((last - '°¡') % 28 != 0) == hasFinal;
    }

    private static int CountHangulStrokes(string word)
    {
        int total = 0;
        foreach (char letter in word)
        {
            int syllable = letter - '°¡';
            if (syllable < 0 || syllable > 'ÆR' - '°¡') continue;
            total += InitialStrokes[syllable / 588] + VowelStrokes[syllable / 28 % 21];

            string final = Finals[syllable % 28];
            // Compound finals list the combined symbol first, followed by its components.
            for (int i = final.Length == 3 ? 1 : 0; i < final.Length; i++)
                total += InitialStrokes[Initials.IndexOf(final[i])];
        }
        return total;
    }
}
