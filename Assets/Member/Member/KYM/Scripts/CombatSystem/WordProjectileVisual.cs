using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Projectile), typeof(BoxCollider2D))]
    public class WordProjectileVisual : MonoBehaviour
    {
        [SerializeField] private Font _font;
        [SerializeField] private Color _color = Color.white;
        [SerializeField, Min(0.05f)] private float _height = 0.6f;
        [SerializeField, Min(0.1f)] private float _maximumWidth = 4f;
        [SerializeField] private string _sortingLayer = "Default";
        [SerializeField] private int _sortingOrder = 5;

        private TextMesh _text;
        private Font _runtimeFont;

        public void SetWord(string word)
        {
            if (_text == null)
            {
                var visual = new GameObject("Word", typeof(TextMesh));
                visual.layer = gameObject.layer;
                visual.transform.SetParent(transform, false);
                // Projectile faces left by rotating 180 degrees; keep the word readable.
                visual.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                _text = visual.GetComponent<TextMesh>();
                _text.anchor = TextAnchor.MiddleCenter;
                _text.alignment = TextAlignment.Center;
                _text.fontSize = 64;
                _text.characterSize = 1f;
                _text.richText = false;
                if (_font == null)
                {
                    _runtimeFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 64);
                    _font = _runtimeFont;
                }
                _text.font = _font;
                var mesh = _text.GetComponent<MeshRenderer>();
                mesh.sharedMaterial = _font.material;
                mesh.sortingLayerName = _sortingLayer;
                mesh.sortingOrder = _sortingOrder;
            }
            _text.text = (word ?? string.Empty).Replace('\n', ' ').Replace('\r', ' ');
            _text.color = _color;
            _text.transform.localScale = Vector3.one;
            Bounds bounds = _text.GetComponent<MeshRenderer>().localBounds;
            float scale = Mathf.Min(_height / Mathf.Max(0.001f, bounds.size.y),
                _maximumWidth / Mathf.Max(0.001f, bounds.size.x));
            _text.transform.localScale = Vector3.one * scale;
            _text.transform.localPosition = _text.transform.localRotation * (-bounds.center * scale);
            BoxCollider2D hitbox = GetComponent<BoxCollider2D>();
            hitbox.offset = Vector2.zero;
            hitbox.size = new Vector2(Mathf.Max(0.05f, bounds.size.x * scale),
                Mathf.Max(0.05f, bounds.size.y * scale));
        }

        private void OnDestroy()
        {
            if (_runtimeFont != null)
                Destroy(_runtimeFont);
        }
    }
}
