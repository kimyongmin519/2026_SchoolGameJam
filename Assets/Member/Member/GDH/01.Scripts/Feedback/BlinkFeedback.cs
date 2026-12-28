using GGMLib.CoreLibrary;
using UnityEngine;

namespace GDH
{
    public class BlinkFeedback : AbstractFeedback
    {
        private static readonly int BloomValueHash = Shader.PropertyToID("_BloomValue");
        private static readonly int IntensityHash = Shader.PropertyToID("_Intensity");

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField, Min(0.01f)] private float duration = 0.15f;

        private Material material;
        private float remaining;

        private void Awake()
        {
            // material은 이 렌더러 전용 복사본이라 다른 적은 함께 깜빡이지 않는다.
            material = spriteRenderer.material;
        }

        public override void CreateFeedback()
        {
            remaining = duration;
            material.SetFloat(BloomValueHash, 1f);
        }

        public override void StopFeedback()
        {
            remaining = 0f;
            material.SetFloat(BloomValueHash, 0f);
        }

        private void Update()
        {
            if (remaining <= 0f) return;

            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            material.SetFloat(BloomValueHash, remaining / duration > 0 ? 1 : 0);
            material.SetFloat(IntensityHash, Mathf.Max(1f, remaining / duration * 10));
        }
        private void OnDisable()
        {
            StopFeedback();
        }
        private void OnDestroy()
        {
            Destroy(material);
        }
    }
}
