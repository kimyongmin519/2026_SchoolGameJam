using KYM.EffectSystem;
using UnityEngine;

namespace JJK.Effect
{
    // 픽셀 스프라이트 시트를 한 번 재생하는 이펙트. 크기 변화와 페이드는 프레임 그림에 들어 있음
    public class FrameEffect : AbstractEffect, IEffect
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(0.01f)] private float frameTime = 0.05f;

        private float _elapsed;

        protected override void OnPlay(Color color)
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer == null || frames == null || frames.Length == 0 || frameTime <= 0f)
            {
                Debug.LogWarning("FrameEffect needs a SpriteRenderer, at least one frame, and a positive frame time.", this);
                Stop();
                return;
            }

            _elapsed = 0f;
            spriteRenderer.color = color;
            spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            if (!IsPlaying)
                return;

            _elapsed += Time.deltaTime;
            int index = (int)(_elapsed / frameTime);

            if (index < frames.Length)
                spriteRenderer.sprite = frames[index];
            else
                Finish();
        }

        protected override void OnStop()
        {
            _elapsed = 0f;
            if (spriteRenderer != null)
                spriteRenderer.sprite = null;
        }
    }
}
