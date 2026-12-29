using UnityEngine;

namespace PCM
{
    [CreateAssetMenu(menuName = "PCM/Word Board Rule")]
    public sealed class WordBoardRule : ScriptableObject
    {
        [SerializeField] private WordBoard.Rule rule;
        public WordBoard.Rule Rule => rule;
    }

    internal static class WordBoardRuleValues
    {
        private static readonly char[] Consonants = "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎ".ToCharArray();
        private static readonly char[] Vowels = "ㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ".ToCharArray();
        internal static readonly int[] Lengths = { 1, 2, 3 };
        internal static readonly float[] Operands = { 2f, 3f };
        internal static readonly WordBoard.Operation[] Operations =
        {
            WordBoard.Operation.Add, WordBoard.Operation.Subtract,
            WordBoard.Operation.Multiply, WordBoard.Operation.Divide
        };

        internal static T Pick<T>(T[] values) => values[UnityEngine.Random.Range(0, values.Length)];

        internal static string DrawText(WordBoard.Rule rule)
        {
            if (rule == WordBoard.Rule.StartsWithInitial) return Pick(Consonants).ToString();
            if (rule == WordBoard.Rule.Contains)
                return Pick(UnityEngine.Random.Range(0, 2) == 0 ? Consonants : Vowels).ToString();
            return "";
        }
    }
}
