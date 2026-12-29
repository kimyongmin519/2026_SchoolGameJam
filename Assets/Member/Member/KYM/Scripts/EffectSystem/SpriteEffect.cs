using UnityEngine;

namespace KYM.EffectSystem
{
    [RequireComponent(typeof(SpriteRenderer))]
    [AddComponentMenu("KYM/Effects/Sprite Effect")]
    public sealed class SpriteEffect : PooledEffect
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField, Min(0.001f)] private float _frameTime = 0.05f;

        private SpriteRenderer _spriteRenderer;
        private float _elapsed;

        protected override void OnPlay(EffectPlayData data)
        {
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_frames == null || _frames.Length == 0 || _frameTime <= 0f)
            {
                Debug.LogWarning("Assign sprite frames and a positive frame time.", this);
                Stop();
                return;
            }

            _elapsed = 0f;
            _spriteRenderer.color = data.Color;
            _spriteRenderer.sprite = _frames[0];
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            _elapsed += Time.deltaTime;
            int frame = (int)(_elapsed / _frameTime);
            if (frame >= _frames.Length)
                Stop();
            else
                _spriteRenderer.sprite = _frames[frame];
        }

        protected override void OnStop()
        {
            _elapsed = 0f;
            if (_spriteRenderer != null)
                _spriteRenderer.sprite = null;
        }
    }
}
