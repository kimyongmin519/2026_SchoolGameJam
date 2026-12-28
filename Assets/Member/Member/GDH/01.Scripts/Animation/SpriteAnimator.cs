using GGMLib.AnimateSystem;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// AnimParamSO로 Animator의 파라미터를 바꾸고, 스프라이트의 좌우 방향을 맞춘다.
    /// 실제 그림은 Animator Controller의 클립이 정한다.
    /// </summary>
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

            // 컨트롤러가 없으면 파라미터를 바꿀 때마다 경고가 나오므로 여기서 한 번만 알린다.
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
    }
}
