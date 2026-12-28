# MeleeWeapon

`MeleeWeapon : Weapon`은 기존 무기 데이터, 조각 전환, EventChannel, E키 러쉬 기능을 상속합니다. 좌클릭 기본 공격은 **장착한 WeaponDataSO의 `Combo Attacks`** 순서대로 진행합니다. 무기마다 서로 다른 AnimParamSO 배열과 콤보 타수를 지정할 수 있습니다.

## 설정

1. 기존 Weapon 대신 MeleeWeapon을 사용하거나 `GameObject > KYM > Melee Weapon`으로 만듭니다. Weapon과 MeleeWeapon을 같은 오브젝트에 함께 붙이지 않습니다.
2. Sword.asset, Hammer.asset 등 **각 WeaponDataSO의 `Combo Attacks`**에 타격 순서대로 AnimParamSO를 넣습니다. 배열 크기가 1이면 1타, 3이면 3타 콤보입니다. 데이터 배열이 비었을 때만 MeleeWeapon 컴포넌트의 배열을 기본값으로 사용하며, 두 배열이 모두 비면 공격하지 않습니다. 예제 프리팹의 기본값 배열은 비워 두었습니다.
3. 각 AnimParamSO의 `Param Name`에 **Animator 상태 이름 또는 전체 경로**를 넣습니다. 예: `Base Layer.SwordSwing`. PlayerRenderer는 `Animator.Play(stateHash, layer, 0f)`로 해당 상태를 처음부터 직접 재생합니다. Animator 파라미터와 공격 시작 전환은 필요하지 않습니다. 상태 이름은 애니메이션 클립 파일명과 다를 수 있습니다.
4. `Renderer`는 PlayerRenderer입니다. 비어 있으면 부모에서 찾으므로, 무기를 플레이어 Visual의 손 아래에 배치하면 됩니다. `Animation Layer` 기본값은 0입니다.
5. 각 클립 끝에 `AgentTrigger.AnimationEndTrigger` Animation Event를 둡니다. `AttackEventTrigger`는 기존 타격/VFX 이벤트입니다. 비반복 애니메이션의 normalizedTime이 1에 도달해도 종료를 처리하지만, 명시적인 종료 이벤트가 권장됩니다. 공격 종료 후 Idle로 돌아오는 Animator 전환도 연결합니다.

장착 자세의 회전은 무기 데이터의 `Equipped Local Euler Angles`로 지정합니다. 공격 중에는 애니메이션 회전이 우선하고, 종료 후 해당 무기의 기본 장착 회전으로 복구합니다. 애니메이션 클립을 추가하거나 수정하지 않고 무기별 대기 방향을 조절할 수 있습니다.

## 콤보 규칙

- 클릭 시 첫 공격을 시작합니다. 공격 도중의 클릭은 다음 공격을 **한 번만** 예약합니다. 여러 번 클릭해도 여러 타격을 미리 쌓지 않습니다.
- 현재 공격이 끝난 다음 프레임부터 예약한 다음 타격을 시작합니다. 공격 중 클릭으로 현재 타격을 끊지 않습니다.
- 예약이 없으면 자동으로 다음 타격이 나오지 않습니다. 종료 후 `Combo Reset Delay`(기본 0.6초) 안에 클릭하면 다음 타격, 시간이 지나면 1타입니다.
- 마지막 타격 다음에는 다시 1타로 순환합니다. 무기 교체 시작, 비활성화, 애니메이션 취소 시 예약 입력과 콤보를 초기화합니다.
- 주먹 러쉬 데이터가 장착되어 있으면 기존 E키 러쉬를 사용하며 좌클릭 콤보는 실행하지 않습니다.
- null 항목, 존재하지 않는 Animator 상태, 잘못된 Animator Layer는 경고 후 콤보를 초기화합니다. 재생 전 `Animator.HasState`로 상태를 확인합니다.

## 연결된 예제

`WeaponExample.prefab`, `FistWeapon.prefab`은 MeleeWeapon을 사용합니다. 공격 배열은 프리팹이 아닌 무기 데이터에 연결되어 있습니다.

- Sword.asset: `MeleeAttack1`의 Param Name은 `Base Layer.SwordSwing`, `MeleeAttack2`는 `Base Layer.SwordSwing2`입니다.
- Hammer.asset: `HammerAttack1`, `HammerAttack2`는 현재 프로젝트에 있는 `Base Layer.HammerSwing` 상태를 사용합니다. 기존 2타 배열을 유지하며 각 타격에서 같은 해머 상태를 처음부터 재생합니다. 별도 타격 클립을 준비하면 각 항목의 Param Name을 해당 상태로 바꾸면 됩니다.
- Spear.asset: `SpearAttack`의 Param Name은 기존 `Base Layer.SpearStab` 상태입니다.
- Fist.asset: 기본 공격 배열은 비어 있고, 기존 E키 연속 펀치 러쉬를 사용합니다.

각 AnimParamSO는 `03.GameAssets/AnimParams/`, 클립은 `01.Graphics/Animations/Player/`에 있습니다. Visual Controller의 공격 시작용 트리거 파라미터와 Any State 전환을 제거했습니다. 각 공격 상태의 Idle 복귀 전환과 기존 Animation Event는 유지합니다. Play 중 Weapon Inspector에서 무기를 교체하면 해당 무기의 좌클릭 콤보를 사용합니다. 교체 시작 시 이전 입력 예약과 콤보를 지우므로 새 무기는 항상 1타부터 시작합니다.

코드에서는 `weapon.TryAttack()`으로 입력을 전달합니다. `MeleeWeapon.ComboCount`는 전체 타수, `CurrentComboStep`은 현재 타수(1부터 시작, 대기 시 0), `IsAttacking`은 타격 진행 여부입니다. `ComboAttackStarted(int step)` 이벤트는 각 타격 시작 시 발생합니다. `ResetCombo()`로 예약과 진행 상태를 취소할 수 있습니다.

`MeleeComboSequence`는 입력 예약과 타수 순서만 담당하는 내부 C# 클래스이며 Animator 재생은 PlayerRenderer가 담당합니다. 타격 이벤트 시 OverlapDamageCaster가 무기 데이터의 범위를 검사하고 팀 IDamagable.TakeDamage를 호출합니다. 타격 이벤트가 없는 클립은 Attack Hit Normalized Time에 한 번 검사합니다. 자세한 설정은 OverlapDamageCaster.md를 참고하세요.
