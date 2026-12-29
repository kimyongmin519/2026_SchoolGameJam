using PCM;
using UnityEngine;

namespace GDH
{
    /// <summary>글자와 조건이 고정된 튜토리얼 단어판 하나.</summary>
    [CreateAssetMenu(fileName = "TutorialBoardSO", menuName = "GDH/TutorialBoardSO")]
    public class TutorialBoardSO : ScriptableObject
    {
        public enum Goal { AnyWord, MatchCondition, AvoidCondition, MinPower }

        [Header("안내")]
        [SerializeField] private TutorialGuideText guide;
        [Tooltip("사전에 있는 단어지만 목표에 맞지 않을 때 보여 줄 글. {0}은 고른 단어, {1}은 점수")]
        [SerializeField, TextArea(1, 2)] private string wrongWord;

        [Header("판")]
        [Tooltip("한 줄이 판의 한 행이 된다. 모든 줄의 글자 수가 같아야 한다.")]
        [SerializeField, TextArea(5, 8)] private string letters;
        [Tooltip("힌트로 반짝일 단어. 판 위에 있어야 한다.")]
        [SerializeField] private string answer;
        [Tooltip("끄면 한 번 틀린 뒤에 힌트가 나온다.")]
        [SerializeField] private bool showAnswerAtStart;

        [Header("조건")]
        [SerializeField] private bool hasCondition = true;
        [SerializeField] private WordBoard.Rule rule;
        [SerializeField] private string requiredText;
        [SerializeField, Min(1)] private int requiredLength = 2;
        [SerializeField] private WordBoard.Operation operation;
        [SerializeField, Min(0f)] private float operand = 2f;

        [Header("목표")]
        [SerializeField] private Goal goal;
        [SerializeField, Min(0f)] private float minPower;
        [Tooltip("켜면 실제 게임처럼 덮개로 가렸다가 시간 제한을 건다.")]
        [SerializeField] private bool isTimed;

        public TutorialGuideText Guide => guide;
        public string WrongWord => wrongWord;
        public string Letters => letters;
        public string Answer => answer;
        public bool ShowAnswerAtStart => showAnswerAtStart;
        public bool HasCondition => hasCondition;
        public WordBoard.Rule Rule => rule;
        public string RequiredText => requiredText;
        public int RequiredLength => requiredLength;
        public WordBoard.Operation Operation => operation;
        public float Operand => operand;
        public Goal ClearGoal => goal;
        public float MinPower => minPower;
        public bool IsTimed => isTimed;
    }
}
