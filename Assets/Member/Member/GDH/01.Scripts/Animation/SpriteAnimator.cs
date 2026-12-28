using GGMLib.ModuleSystems;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 스프라이트 배열을 순서대로 보여주는 가벼운 애니메이터.
    /// Animator Controller 없이 동작해서 적이 많이 나오는 게임에 알맞다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimator : MonoBehaviour, IModule
    {
        private SpriteRenderer spriteRenderer;
        private Sprite[] frames;
        private float framesPerSecond;
        private bool isLoop;
        private float elapsed;

        public void Initialize(ModuleOwner owner)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>초당 프레임 수에 맞춰 반복 재생한다.</summary>
        public void PlayLoop(Sprite[] sprites, float fps)
        {
            Play(sprites, fps, true);
        }

        /// <summary>duration 동안 모든 프레임을 한 번 재생하고 마지막 프레임에서 멈춘다.</summary>
        public void PlayOnce(Sprite[] sprites, float duration)
        {
            int count = sprites != null ? sprites.Length : 0;
            Play(sprites, count / Mathf.Max(0.01f, duration), false);
        }

        public void SetFlipX(bool isFlipped)
        {
            spriteRenderer.flipX = isFlipped;
        }

        private void Play(Sprite[] sprites, float fps, bool loop)
        {
            // 스프라이트를 아직 넣지 않은 상태라면 재생 중이던 애니메이션을 유지한다.
            if (sprites == null || sprites.Length == 0) return;

            frames = sprites;
            framesPerSecond = fps;
            isLoop = loop;
            elapsed = 0f;
            spriteRenderer.sprite = frames[0];
        }

        private void Update()
        {
            if (frames == null) return;

            elapsed += Time.deltaTime;

            int index = (int)(elapsed * framesPerSecond);
            index = isLoop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
            spriteRenderer.sprite = frames[index];
        }
    }
}
