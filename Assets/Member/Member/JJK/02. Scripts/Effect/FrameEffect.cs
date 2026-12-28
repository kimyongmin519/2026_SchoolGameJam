using UnityEngine;

namespace JJK.Effect
{
    // 픽셀 스프라이트 시트를 한 번 재생하는 이펙트. 크기 변화와 페이드는 프레임 그림에 들어 있음
    public class FrameEffect : AbstractEffect
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(0.01f)] private float frameTime = 0.05f;

        private float _elapsed;

        protected override void OnPlay(Color color)
        {
            _elapsed = 0f;
            spriteRenderer.color = color;
            spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            int index = (int)(_elapsed / frameTime);

            if (index < frames.Length)
                spriteRenderer.sprite = frames[index];
            else
                Finish();
        }
    }
}
