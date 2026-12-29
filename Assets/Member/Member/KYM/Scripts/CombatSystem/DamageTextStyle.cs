using TMPro;
using UnityEngine;

namespace KYM.CombatSystem
{
    public sealed class DamageTextStyle : ScriptableObject
    {
        [SerializeField] internal TMP_FontAsset _font;
        [SerializeField] internal Material _fontMaterial;
        [SerializeField, Min(.01f)] internal float _fontSize = 6f;
        [SerializeField] internal Color _textColor = Color.white;
        [SerializeField] internal Color _outlineColor = Color.black;
        [SerializeField, Range(0f, .5f)] internal float _outlineWidth = .26f;
        [SerializeField] internal Sprite _impactSprite;
        [SerializeField, Min(0f)] internal float _impactScale = 1.05f;
        [SerializeField] internal Vector2 _spawnOffset = new Vector2(0f, .38f);
        [SerializeField, Min(0f)] internal float _randomRotationRange = 8f;
        [SerializeField] internal Vector2 _randomPositionRange = new Vector2(.17f, .09f);
        [SerializeField, Min(.01f)] internal float _duration = .65f;
        [SerializeField, Min(0f)] internal float _normalPopDistance = .85f;
        [SerializeField, Min(0f)] internal float _riseDistance = .82f;
        [SerializeField, Min(1f)] internal float _popScale = 1.25f;
        [SerializeField] internal AnimationCurve _animationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField, Min(0)] internal int _prewarmCount = 12;
    }
}
