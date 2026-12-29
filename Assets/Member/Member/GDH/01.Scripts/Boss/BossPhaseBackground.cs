using KYM.Enemies.Bosses;
using UnityEngine;

namespace GDH
{
    /// <summary>보스가 페이즈 2에 들어가면 배경 매터리얼을 페이즈 2용 매터리얼로 서서히 바꾼다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BossPhaseBackground : MonoBehaviour
    {
        [SerializeField] private BossPhaseModule phases;
        [Tooltip("지금 배경과 같은 셰이더를 써야 한다. 색만 다르게 하고 Speed 같은 움직임 값은 같게 둔다.")]
        [SerializeField] private Material phaseTwoMaterial;
        [Tooltip("색이 완전히 바뀌는 데 걸리는 시간(초)")]
        [SerializeField, Min(0f)] private float blendDuration = 1.5f;

        private Material _phaseOneMaterial;
        private Material _blended;
        private float _target;
        private float _blend;

        private void Awake()
        {
            var background = GetComponent<SpriteRenderer>();
            _phaseOneMaterial = background.sharedMaterial;
            // 매터리얼 에셋이 바뀌지 않도록 복사본의 색을 바꾼다.
            _blended = new Material(_phaseOneMaterial);
            background.sharedMaterial = _blended;
        }

        private void Update()
        {
            // 보스가 쓰러져 사라져도 마지막 색을 유지한다.
            if (phases != null) _target = phases.CurrentPhase >= 2 ? 1f : 0f;
            if (Mathf.Approximately(_blend, _target)) return;

            _blend = blendDuration > 0f
                ? Mathf.MoveTowards(_blend, _target, Time.deltaTime / blendDuration)
                : _target;
            _blended.Lerp(_phaseOneMaterial, phaseTwoMaterial, Mathf.SmoothStep(0f, 1f, _blend));
        }

        private void OnDestroy() => Destroy(_blended);
    }
}
