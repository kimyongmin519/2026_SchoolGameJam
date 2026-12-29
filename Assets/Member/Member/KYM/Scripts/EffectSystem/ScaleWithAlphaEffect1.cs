using UnityEngine;

namespace KYM.EffectSystem
{
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("KYM/Effects/Scale With Alpha Effect")]
    public sealed class ScaleWithAlphaEffect1 : PooledEffect
    {
        [SerializeField, Min(0f)] private float _startScale = 0.5f;
        [SerializeField, Min(0f)] private float _endScale = 1.5f;
        [SerializeField, Min(0.001f)] private float _duration = 0.5f;

        private SpriteRenderer[] _renderers;
        private Color[] _originalColors;
        private Vector3 _originalScale;
        private Color _playColor;
        private float _elapsed;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalColors = new Color[_renderers.Length];

            for (int i = 0; i < _renderers.Length; i++)
                _originalColors[i] = _renderers[i].color;

            _originalScale = transform.localScale;
        }

        protected override void OnPlay(EffectPlayData data)
        {
            if (_duration <= 0f)
            {
                Debug.LogWarning("Scale with alpha effect duration must be positive.", this);
                Stop();
                return;
            }

            _elapsed = 0f;
            _playColor = data.Color;
            transform.localScale = _originalScale * _startScale;

            foreach (SpriteRenderer spriteRenderer in _renderers)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = _playColor;
            }
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            _elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(_elapsed / _duration);
            float scale = Mathf.Lerp(_startScale, _endScale, progress);
            transform.localScale = _originalScale * scale;

            foreach (SpriteRenderer spriteRenderer in _renderers)
            {
                if (spriteRenderer == null)
                    continue;

                Color color = _playColor;
                color.a *= 1f - progress;
                spriteRenderer.color = color;
            }

            if (progress >= 1f)
                Stop();
        }

        protected override void OnStop()
        {
            _elapsed = 0f;
            transform.localScale = _originalScale;

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].color = _originalColors[i];
            }
        }
    }
}