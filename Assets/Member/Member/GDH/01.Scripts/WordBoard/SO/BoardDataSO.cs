using UnityEngine;

namespace GDH
{

    [CreateAssetMenu(fileName = "BoardDataSO", menuName = "GDH/BoardDataSO")]
    public class BoardDataSO : ScriptableObject
    {
        [Header("판")]
        [SerializeField] private Vector2 cellSize = new(0.99f, 0.9f);
        [SerializeField, Min(0f)] private float lineWidth = 0.02f;
        [SerializeField, Min(0f)] private float borderWidth = 0.06f;

        [Header("모양")]
        [Tooltip("비워 두면 기본 폰트를 쓰고, 한글은 실행하는 기기의 시스템 폰트로 표시된다.")]
        [SerializeField] private Font font;
        [Tooltip("칸의 짧은 변에 대한 글자 크기 비율")]
        [SerializeField, Range(0.1f, 1f)] private float letterScale = 0.5f;
        [SerializeField] private Color cellColor = new(1f, 1f, 0.88f);
        [SerializeField] private Color lineColor = Color.black;
        [SerializeField] private Color letterColor = Color.black;
        [SerializeField] private Color selectedColor = Color.yellow;
        [SerializeField] private int sortingOrder;
        public Vector2 CellSize => cellSize;
        public float LineWidth => lineWidth;
        public float BorderWidth => borderWidth;
        public Color CellColor => cellColor;
        public Color LineColor => lineColor;
        public Color LetterColor => letterColor;
        public Color SelectedColor => selectedColor;
        public int SortingOrder => sortingOrder;
    }
}
