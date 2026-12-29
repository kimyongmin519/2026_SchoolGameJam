using UnityEngine;

namespace PCM
{
    [CreateAssetMenu(menuName = "PCM/Word Board Rule")]
    public sealed class WordBoardRule : ScriptableObject
    {
        [SerializeField] private WordBoard.Rule rule;
        [SerializeField, Min(0)] private int minimumBonus = 2;
        [SerializeField, Min(0)] private int maximumBonus = 5;

        public WordBoard.Rule Rule => rule;
        public int MinimumBonus => minimumBonus;
        public int MaximumBonus => Mathf.Max(minimumBonus, maximumBonus);
    }
}
