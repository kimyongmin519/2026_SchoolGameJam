using GGMLib.AnimateSystem;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace GDH
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public class SpriteAnimator : MonoBehaviour, IModule
    {
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private bool canAnimate;

        public void Initialize(ModuleOwner owner)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            canAnimate = animator != null && animator.runtimeAnimatorController != null;
            if (!canAnimate)
                Debug.LogWarning($"{owner.name}: Animator나 Animator Controller가 없어 애니메이션이 재생되지 않습니다.", this);
        }

        public void SetParam(AnimParamSO param, bool value)
        {
            if (!canAnimate || param == null) return;

            animator.SetBool(param.ParamHash, value);
        }

        public void SetFlipX(bool isFlipped)
        {
            spriteRenderer.flipX = isFlipped;
        }

        public void SetColor(Color color)
        {
            spriteRenderer.color = color;
        }
    }
}
