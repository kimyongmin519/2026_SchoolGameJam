using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 빈 오브젝트에 붙이면 실행할 때 그 위치를 중심으로 단어 판을 만든다.
    /// 다시 만들려면 <see cref="Generate"/>를 호출하거나 컴포넌트 메뉴의 "판 다시 생성"을 누른다.
    /// </summary>
    public class TestWordBoard : MonoBehaviour
    {
        private const int FontResolution = 64;

        [Header("단어")]
        [SerializeField] private List<string> words = new()
        {
            "콘소메맛팝콘", "티머니카드", "갈아만든배", "수학의정석", "야구배트", "델리만쥬", "육개장", "사발면",
            "배트맨", "축구공", "솔방울", "메로나", "초콜릿", "떡볶이", "운동장", "선생님", "급식실", "도서관",
            "칠판", "지우개", "연필", "교과서", "실내화", "자전거", "우산", "냉장고", "선풍기", "고무장갑",
            "프라이팬", "소화기", "장난감", "비누", "수박", "바나나", "고구마", "김치", "라면", "고양이",
            "강아지", "호랑이", "기타", "피아노", "안경", "모자", "장화", "가위", "망치", "빗자루"
        };
        [SerializeField, Min(1)] private int wordCount = 24;
        [Tooltip("같은 글자가 있을 때 다른 단어와 그 칸을 공유하도록 놓을 확률")]
        [SerializeField, Range(0f, 1f)] private float overlapChance = 0.5f;

        [Header("판")]
        [SerializeField, Min(1)] private int columns = 10;
        [SerializeField, Min(1)] private int rows = 10;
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
        [SerializeField] private int sortingOrder;

        private Sprite squareSprite;
        private Material squareMaterial;
        private GameObject boardRoot;

        /// <summary>현재 판의 글자와 단어 위치.</summary>
        public WordBoardData Data { get; private set; }

        private void Start()
        {
            Generate();
        }

        private void OnDestroy()
        {
            Destroy(squareSprite);
            Destroy(squareMaterial);
        }

        [ContextMenu("판 다시 생성")]
        public void Generate()
        {
            if (Application.isPlaying == false)
            {
                Debug.LogWarning("판은 플레이 모드에서만 생성할 수 있습니다.", this);
                return;
            }
            if (words.All(string.IsNullOrWhiteSpace))
            {
                Debug.LogError("단어 목록이 비어 있어 판을 만들 수 없습니다.", this);
                return;
            }

            Data = TestWordBoardGenerator.Generate(words, columns, rows, wordCount, overlapChance, new System.Random());
            if (Data.Placements.Count < wordCount)
                Debug.LogWarning($"단어 {wordCount}개 중 {Data.Placements.Count}개만 놓았습니다. " +
                                 "단어 목록을 늘리거나, 판을 키우거나, 단어 수를 줄여 주세요.", this);

            BuildBoard();
        }

        private void BuildBoard()
        {
            if (boardRoot != null)
                Destroy(boardRoot);
            if (squareSprite == null)
                CreateSquareAssets();

            boardRoot = new GameObject("Board");
            boardRoot.transform.SetParent(transform, false);

            // 선 색으로 칠한 판 위에 조금 작은 칸들을 올려, 칸 사이의 틈이 선으로 보이게 한다.
            Vector2 boardSize = new(columns * cellSize.x, rows * cellSize.y);
            CreateSquare("Background", boardRoot.transform, Vector2.zero, boardSize + Vector2.one * (borderWidth * 2f),
                lineColor, sortingOrder);

            Font letterFont = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Vector2 firstCell = new((cellSize.x - boardSize.x) * 0.5f, (boardSize.y - cellSize.y) * 0.5f);

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    Vector2 position = firstCell + new Vector2(x * cellSize.x, -y * cellSize.y);
                    CreateCell(x, y, position, letterFont);
                }
            }
        }

        private void CreateCell(int x, int y, Vector2 position, Font letterFont)
        {
            GameObject cell = new($"Cell ({x}, {y})");
            cell.transform.SetParent(boardRoot.transform, false);
            cell.transform.localPosition = position;

            CreateSquare("Square", cell.transform, Vector2.zero, cellSize - Vector2.one * lineWidth, cellColor,
                sortingOrder + 1);

            GameObject letter = new("Letter");
            letter.transform.SetParent(cell.transform, false);

            TextMesh text = letter.AddComponent<TextMesh>();
            text.font = letterFont;
            text.fontSize = FontResolution;
            // TextMesh의 글자 높이는 fontSize * characterSize * 0.1이다.
            text.characterSize = Mathf.Min(cellSize.x, cellSize.y) * letterScale * 10f / FontResolution;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = letterColor;
            text.text = Data.Letters[x, y].ToString();

            MeshRenderer letterRenderer = letter.GetComponent<MeshRenderer>();
            letterRenderer.sharedMaterial = letterFont.material;
            letterRenderer.sortingOrder = sortingOrder + 2;
        }

        private void CreateSquare(string objectName, Transform parent, Vector2 position, Vector2 size, Color color,
            int order)
        {
            GameObject square = new(objectName);
            square.transform.SetParent(parent, false);
            square.transform.localPosition = position;
            square.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer squareRenderer = square.AddComponent<SpriteRenderer>();
            squareRenderer.sprite = squareSprite;
            squareRenderer.sharedMaterial = squareMaterial;
            squareRenderer.color = color;
            squareRenderer.sortingOrder = order;
        }

        private void CreateSquareAssets()
        {
            Texture2D texture = Texture2D.whiteTexture;
            Rect area = new(0f, 0f, texture.width, texture.height);
            squareSprite = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), texture.width);

            // URP 2D의 기본 스프라이트 머티리얼은 Light2D가 필요하므로, 조명 없이도 보이는 셰이더를 쓴다.
            squareMaterial = new Material(Shader.Find("Sprites/Default"));
        }
    }
}
