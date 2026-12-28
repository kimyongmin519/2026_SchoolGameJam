using GGMLib.AnimateSystem;
using GGMLib.DatabaseSystem.Runtime;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 적 한 종류의 능력치와 애니메이션 파라미터. 에셋만 새로 만들면 적 종류를 늘릴 수 있다.
    /// DataTableSO에 등록하면 AssetIndex로 찾아 쓸 수 있다.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyData", menuName = "GDH/Enemy Data")]
    public class EnemyDataSO : IndexedAsset
    {
        [field: Header("Stat")]
        [field: SerializeField, Min(1f)] public float MaxHealth { get; private set; } = 10f;
        [field: SerializeField, Min(0f)] public float MoveSpeed { get; private set; } = 2f;

        [field: Header("Attack")]
        [field: SerializeField, Min(0f)] public float AttackDamage { get; private set; } = 5f;

        [field: Tooltip("적과 플레이어의 콜라이더 표면 사이 거리. 작게 두면 접촉 공격이 된다.")]
        [field: SerializeField, Min(0.02f)] public float AttackRange { get; private set; } = 0.1f;

        [field: Tooltip("피해를 준 뒤 다음 공격을 시작할 수 있을 때까지의 시간")]
        [field: SerializeField, Min(0f)] public float AttackCooldown { get; private set; } = 1f;
        [field: SerializeField, Min(0.02f)] public float AttackDuration { get; private set; } = 0.4f;

        [field: Tooltip("공격 동작 중 피해가 들어가는 시점 (0 = 시작, 1 = 끝)")]
        [field: SerializeField, Range(0f, 1f)] public float AttackHitTiming { get; private set; } = 0.5f;

        [field: Header("Hit / Death")]
        [field: Tooltip("맞았을 때 경직되는 시간. 0이면 경직과 넉백이 없다. (보스 등)")]
        [field: SerializeField, Min(0f)] public float HitDuration { get; private set; } = 0.15f;

        [field: Tooltip("받는 넉백 배율. 0이면 밀려나지 않는다.")]
        [field: SerializeField, Min(0f)] public float KnockbackMultiplier { get; private set; } = 1f;
        [field: SerializeField, Min(0f)] public float DeathDuration { get; private set; } = 0.5f;

        [field: Header("Animation - Animator의 Bool 파라미터")]
        [field: SerializeField] public AnimParamSO IdleParam { get; private set; }
        [field: SerializeField] public AnimParamSO MoveParam { get; private set; }
        [field: SerializeField] public AnimParamSO AttackParam { get; private set; }
        [field: SerializeField] public AnimParamSO HitParam { get; private set; }
        [field: SerializeField] public AnimParamSO DeathParam { get; private set; }

        [field: Tooltip("원본 스프라이트가 오른쪽을 보고 있으면 체크")]
        [field: SerializeField] public bool IsSpriteFacingRight { get; private set; } = true;
    }
}
