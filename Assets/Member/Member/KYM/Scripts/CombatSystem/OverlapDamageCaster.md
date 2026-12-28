# 무기 오버랩 데미지

`OverlapDamageCaster`는 Weapon의 IModule입니다. `WeaponExample.prefab`, `FistWeapon.prefab`에 연결했고, 새 Weapon에도 RequireComponent로 추가됩니다. 팀 코드의 `GDH.IDamagable.TakeDamage(float damage, Vector2 knockback)`를 직접 호출합니다. `HealthModule`의 체력 감소, OnDamaged, OnDeath 처리는 팀 구현을 그대로 사용합니다.

## 무기별 설정

각 WeaponDataSO에서 다음을 조절합니다.

- `Attack Damage`: 타격 한 번에 줄 피해입니다.
- `Knockback Force`: 공격 원점에서 대상 쪽으로 전달할 넉백 벡터의 크기입니다. 실제 피격 이동은 팀 적의 피격 상태가 처리합니다.
- `Overlap Shape`: Circle / Box / Capsule입니다.
- `Overlap Offset`: 공격 원점에서 범위 중심까지의 위치입니다. 로컬 +Y가 전방입니다.
- `Overlap Size`: Box / Capsule의 너비와 길이입니다.
- `Overlap Radius`: Circle의 반지름입니다.
- `Overlap Angle`, `Capsule Direction`: 범위의 추가 회전과 캡슐 방향입니다.
- `Damage Layers`, `Hit Triggers`: 검사할 콜라이더 레이어와 트리거 포함 여부입니다.
- `Attack Hit Normalized Time`: 클립에 타격 이벤트가 없을 때 사용할 판정 시점(0~1)입니다.
- `Rush Damage Interval`: 러쉬의 데미지 간격입니다. 연출용 주먹 개수와 독립적입니다.

기본 프로필은 다음과 같습니다. 수치는 플레이 밸런스에 맞춰 데이터에서 바꿉니다.

| 무기 | 데미지 | 범위 | 중심 오프셋 | 크기 |
| --- | ---: | --- | --- | --- |
| Sword | 5 | Box | (0, 1.1) | 1.8 × 1.5 |
| Hammer | 8 | Circle | (0, 1) | 반지름 1.25 |
| Spear | 6 | Capsule | (0, 1.5) | 0.65 × 2.5 |
| Fist | 1 | Box | (0, 1) | 1.5 × 1.8, 0.1초마다 반복 |

`Cast Origin`을 비우면 부모 PlayerRenderer(Visual)를 사용합니다. 범위는 월드 단위이며 작은 손/무기 스케일에 줄어들지 않습니다. 무기의 Equipped Local Euler Angles와 별개로 Visual의 조준 방향을 따릅니다. 무기를 선택하고 Scene Gizmos를 켜면 주황색 범위를 볼 수 있습니다.

## 판정 흐름

근접 공격은 시작할 때 타격 세션을 열고, `AgentTrigger.OnAttackEvent` 시점에 한 번 오버랩을 검사합니다. 이벤트가 없는 클립은 설정한 normalized time에 검사합니다. 같은 타격에서 이벤트가 반복되어도 피해는 한 번입니다. Melee 공격은 Loop Time이 켜진 클립도 한 주기 뒤 Idle로 돌아옵니다. 길이가 0인 클립에는 표현할 공격 구간이 없으므로 진행률을 완료로 처리합니다. 애니메이션 클립은 수정하지 않습니다.

Spear는 기존 `Base Layer.SpearStab` 상태를 가리키는 SpearAttack 데이터를 연결했습니다. Animator.Play 기반 재생을 유지합니다.

러쉬는 준비 시간이 지난 뒤 Rush Damage Interval마다 새 타격으로 검사합니다. 화면에 주먹을 더 많이 생성해도 데미지 횟수가 함께 늘어나지 않습니다. 키 해제, 무기 교체, 비활성화 이후에는 새 데미지를 주지 않습니다. 느린 프레임에 밀린 피해를 한꺼번에 몰아서 주지 않습니다.

콜라이더 자신/부모의 IDamagable을 먼저 찾고, 없으면 가장 가까운 ModuleOwner의 자식에서 찾습니다. 팀 적처럼 몸 콜라이더와 HealthModule이 형제인 구조도 지원합니다. ModuleOwner가 없으면 Rigidbody2D의 자식도 확인합니다. 같은 HealthModule을 공유하는 여러 콜라이더는 한 대상으로 취급하고, 자기 자신과 이미 죽었거나 비활성화된 대상은 제외합니다. 목록 기반 Physics2D 쿼리를 사용하므로 고정 크기 버퍼로 많은 대상을 잘라내지 않습니다.

## 검증

`Tools > KYM > Verify Overlap Damage`를 Edit Mode에서 실행합니다. 임시 추가 씬에서 팀의 실제 HealthModule과 Physics2D를 사용해 HP 감소, 피격/사망 이벤트, 형제 HealthModule 탐색, 복수 콜라이더 중복 방지, 자기 자신·사망·레이어 제외, 세 가지 모양, 조준 회전, 70개 대상, 공격 취소를 확인합니다. 실제 Animator 타격 이벤트에서의 체력 감소와 러쉬 주먹 밀도를 바꿔도 피해 간격이 유지되는지도 검사합니다. 현재 97개 검증 항목을 통과했습니다. 원래 씬은 보존하며 결과는 `Temp/OverlapDamageVerification/result.txt`에 기록합니다.
