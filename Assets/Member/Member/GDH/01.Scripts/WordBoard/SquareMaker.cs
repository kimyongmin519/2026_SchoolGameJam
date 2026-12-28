using UnityEngine;

namespace GDH
{
    public class SquareMaker
    {
        private Sprite _squareSprite;
        private Material _squareMaterial;

        public Sprite SquareSprite => _squareSprite;
        public Material SquareMaterial => _squareMaterial;
        public void CreateSquare(string objectName, Transform parent, Vector2 position, Vector2 size, Color color,
        int order)
        {
            GameObject square = new(objectName);
            square.transform.SetParent(parent, false);
            square.transform.localPosition = position;
            square.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer squareRenderer = square.AddComponent<SpriteRenderer>();
            squareRenderer.sprite = _squareSprite;
            squareRenderer.sharedMaterial = _squareMaterial;
            squareRenderer.color = color;
            squareRenderer.sortingOrder = order;
        }
        public void CreateSquareAssets()
        {
            Texture2D texture = Texture2D.whiteTexture;
            Rect area = new(0f, 0f, texture.width, texture.height);
            _squareSprite = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), texture.width);

            // URP 2D의 기본 스프라이트 머티리얼은 Light2D가 필요하므로, 조명 없이도 보이는 셰이더를 쓴다.
            _squareMaterial = new Material(Shader.Find("Sprites/Default"));
        }
    }

}