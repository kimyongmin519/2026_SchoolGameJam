# Weapon 사용법

근접 기본 공격은 `MeleeWeapon : Weapon`에서 처리합니다. 현재 `WeaponExample.prefab`과 `FistWeapon.prefab`은 MeleeWeapon을 사용합니다. 각 WeaponDataSO의 `Combo Attacks`에 무기별 AnimParamSO 배열을 지정하며, 배열 길이가 해당 무기의 콤보 타수입니다. AnimParamSO의 Param Name은 Animator 상태 이름/경로이며 `Animator.Play()`로 직접 재생합니다. Sword와 Hammer는 서로 다른 상태와 애니메이션을 사용합니다. 자세한 설정과 입력 규칙은 `MeleeWeapon.md`를 참고하세요. Weapon의 데이터 교체와 조각 전환 API는 그대로 사용합니다.

실제 피해는 무기에 붙은 OverlapDamageCaster가 담당합니다. 각 WeaponDataSO의 Damage / Damage Overlap에서 피해량, 넉백, 범위 모양·크기·위치, 레이어를 지정합니다. 타격 한 번에 범위를 검사해 팀 HealthModule의 체력을 감소시키며, 같은 대상의 여러 콜라이더는 중복 처리하지 않습니다. Scene에서 무기를 선택하면 범위를 볼 수 있습니다. 상세 설정과 검증 메뉴는 OverlapDamageCaster.md를 참고하세요.

빠른 확인: `03.GameAssets/Prefabs/WeaponExample.prefab`을 씬에 넣고 Edit Mode에서 `Initial Weapon`을 변경하면 외형을 바로 확인할 수 있습니다. Play에서는 `Change Target (Play Mode)`에 데이터를 넣고 `Change Weapon (Play Mode)` 버튼을 누르면 변환 연출을 확인할 수 있습니다. 변경 대상 기본값은 Hammer이며 초기 무기는 Sword입니다.

1. `Create > KYM > Combat > Weapon Data`로 무기별 데이터를 만들고 Sprite, Color, Combo Attacks, Equipped Local Euler Angles를 지정합니다.
2. Hierarchy에서 `GameObject > KYM > Weapon`을 선택합니다. 플레이어의 손 Transform 아래에 배치하면 이동과 회전을 그대로 따라갑니다.
3. Weapon의 Initial Weapon을 지정합니다. WeaponFragmentModule의 Fragment Material은 기본으로 WeaponFragments가 연결됩니다. 누락됐다면 `01.Graphics/Materials/WeaponFragments.mat`을 지정합니다.
4. Play에서 Weapon Inspector의 Preview Target을 지정하고 `Change Weapon (Play Mode)` 버튼을 누르면 전환을 확인할 수 있습니다.

`Equipped Local Euler Angles`는 장착 상태에서 손(부모 Transform)을 기준으로 하는 로컬 회전각입니다. X/Y/Z 단위는 도(degrees)이며, 2D 무기의 방향은 주로 Z로 조절합니다. 초기 장착과 교체 완료 시 적용되며, 대기 중에도 유지되어 Animator의 Idle 기본값에 덮어써지지 않습니다. 공격 중에는 기존 애니메이션의 회전이 우선하고, 종료 후 장착 회전으로 돌아옵니다. 현재 Sword/Hammer는 `(0, 0, -90)`, Fist/Spear는 `(0, 0, 0)`으로 지정했습니다. 각 무기 데이터에서 원하는 각도로 바꾸면 됩니다.

게임 코드에서는 `weapon.ChangeWeapon(nextWeaponData)`를 호출합니다. 입력은 기존 InputSystem 콜백에서 이 메서드를 호출하도록 연결하면 됩니다. 임의의 교체 키는 추가하지 않았습니다.

EventChannel을 사용하려면 Weapon의 Event Channel을 지정하고 다음처럼 요청합니다.

```csharp
channel.RaiseEvent(new WeaponChangeRequestedEvent(weapon, nextWeaponData));
```

전환 완료 시 `Weapon.Changed(previous, current)`와 `WeaponChangedEvent`를 발행합니다. CurrentWeapon은 재조립 완료 시 바뀝니다. 전환 중 추가 요청은 마지막 요청 하나를 보관하며, 현재 전환이 끝난 뒤 이어서 진행합니다. 진행 중 목적지와 같은 무기를 요청하면 대기 요청이 취소됩니다. 오브젝트를 비활성화하면 현재 전환 목적지로 확정하고 대기 요청은 취소합니다. 공격 가능 여부는 IsChanging으로 판단할 수 있습니다. 기본 Weapon은 교체를 담당하고, 근접 기본 공격은 MeleeWeapon.TryAttack에서 처리합니다.

## 연출 조정

### Edit Mode 미리보기

씬 또는 Prefab Mode에서 Weapon/MeleeWeapon의 `Initial Weapon`을 변경하면 SpriteRenderer의 스프라이트·색상과 무기의 로컬 장착 회전이 바로 반영됩니다. 참조 중인 WeaponDataSO의 Sprite, Color, Equipped Local Euler Angles를 수정해도 해당 SO를 쓰는 열린 씬의 무기가 함께 갱신됩니다. 선택한 무기의 데미지 범위 Gizmo도 Initial Weapon을 기준으로 표시합니다.

Undo/Redo, 프리팹 열기, Play 종료 후에도 SO 값으로 다시 동기화합니다. Inspector에서 SO를 바꾸면 즉시 적용하고, 0.2초마다 다시 확인해 에디터 변경 이벤트가 누락되어도 갱신합니다. 파생된 외형 값은 씬/프리팹 인스턴스에 기록되며 원본 Prefab asset을 직접 수정하지는 않습니다. Initial Weapon을 비우면 스프라이트를 지우고 색상·회전을 기본값으로 되돌립니다. Animation 창의 미리보기가 제어 중인 개별 프로퍼티만 보호하며, 다른 오브젝트의 모션 미리보기는 이 무기의 갱신을 막지 않습니다. 이 기능은 정적인 외형 미리보기이며 Idle 애니메이션은 Play에서 재생합니다. Play 전용 Change Target은 Edit Mode에서는 표시하지 않습니다.

### 무기별 Idle

각 WeaponDataSO의 `Idle Animation`에 AnimParamSO를 지정합니다. 해당 AnimParamSO의 `Param Name`에는 Animator **0번 레이어의 상태 이름 또는 전체 경로**를 넣습니다(예: `Base Layer.SwordIdle`). 클립 파일명이나 트리거 이름이 아니라 상태 이름입니다. 상태에 원하는 기존 Idle 클립을 연결하고 반복할 모션은 Loop Time을 켜세요. 이 기능은 클립을 자동 생성하지 않습니다.

초기 장착과 무기 교체 시 Idle이 바뀌며, 공격 종료·취소 후에도 현재 무기의 Idle로 복귀합니다. 변환 도중 공격 중이면 Idle 변경이 공격을 끊지 않습니다. Idle은 공격 재생 잠금을 사용하지 않으므로 계속 반복되어도 새 공격을 바로 시작할 수 있습니다. 같은 Idle을 매 프레임 처음부터 다시 재생하지 않습니다.

`Idle Animation`이 비어 있으면 PlayerRenderer의 `Idle State Name`을 사용합니다. 지정한 상태가 없으면 경고 후 기본 Idle을 사용합니다. 유효한 무기별 Idle이 있으면 무기의 고정 장착 회전을 매 프레임 덮어쓰지 않아 Idle 클립에서 무기 회전까지 움직일 수 있습니다. 이 경우 Idle 클립에서 원하는 대기 회전도 지정하세요.

### 변환 설정

- Change Duration: 전체 전환 시간, 기본 0.55초. Time.timeScale을 따릅니다.
- Attack Ready Progress: 기본 0.7. 전환 후반부터 새 무기로 공격하며 남은 조립 연출을 이어갑니다. 0은 전환 시작, 1은 완료 후 공격입니다. CurrentWeapon은 조립 완료 시 바뀌며, 공격에는 AttackWeapon의 애니메이션·데미지·범위를 사용합니다.
- Columns / Rows: 조각 격자 수, 기본 8 × 8. 불투명 영역이 없는 셀은 눈에 보이지 않습니다.
- Scatter Distance: 조각이 모이는 구름의 추가 반경, 로컬 단위입니다.
- Rotation: 조각별 최대 회전각입니다.
- Preload Weapons (Weapon): 교체 가능한 무기 목록입니다. Awake에서 양쪽 전환용 조각 메시를 미리 준비합니다. 예제에는 Sword와 Hammer가 등록되어 있습니다. 로딩 중 `weapon.Prewarm(data)`를 직접 호출해도 됩니다. 전환 도중의 Prewarm 호출은 무시됩니다.

기존 스프라이트 삼각형을 격자로 자르고 UV를 보간하므로 텍스처 Read/Write가 필요하지 않으며 Tight Mesh, 아틀라스 UV를 유지합니다. 조각들은 원래 모양에서 공통 위치로 흩어지고, 중앙 구간에서 텍스처를 부드럽게 교차한 뒤 새 모양으로 모입니다. 조각 전체는 무기마다 하나의 동적 메시로 렌더링합니다. 조각마다 GameObject를 만들지 않습니다.

조각 메시와 렌더러는 스프라이트별로 캐시하고 전환 종료 시 숨겨서 재사용합니다. 미리 준비하지 않은 스프라이트는 첫 사용 때 계산합니다. Columns / Rows / flip이 바뀌면 해당 캐시를 다시 만듭니다. 캐시는 WeaponFragmentModule이 파괴될 때 해제합니다. 시작 비용을 줄이는 대신 준비한 스프라이트마다 전환 역할별 메시와 렌더러를 최대 2개씩 유지합니다. 보이지 않는 조각의 버텍스 계산은 건너뛰고, 회전은 정점마다가 아닌 조각마다 계산하며, 위치와 알파가 변할 때만 메시 버퍼를 갱신합니다. 경계는 보수적으로 잡아 매 프레임 RecalculateBounds를 호출하지 않습니다.

시작 움직임은 EaseOut 곡선으로 즉시 반응하고 새 무기의 교차 표시를 전체 시간의 25%부터 시작합니다(기존 38%). 기본 0.55초 기준 약 0.21초에서 약 0.14초로 앞당긴 연출 설정이며, 실측 처리 시간 개선 수치는 아닙니다. 전환 중 추가 요청을 기다리는 정책과 전체 재조립 시간은 유지합니다.

Profiler CPU Timeline의 `WeaponFragments.Build`는 초기 준비/캐시 재생성 비용이고 `WeaponFragments.BeginTransition`은 교체 시작 비용입니다. 같은 설정으로 미리 준비된 무기를 교체할 때 BeginTransition 안에 Build가 나타나지 않아야 합니다. `Tools > KYM > Verify Weapon Fragments`는 메시 재사용, 캐시 크기, 격자 변경, 클리핑, UV 및 가시성 회귀 검증을 실행합니다.

현재는 URP 2D의 Simple SpriteRenderer, SpriteMask 없음이 지원 범위입니다. 조각 셰이더는 Unlit이므로 일반 무기도 Sprite-Unlit-Default로 설정하면 조명 차이가 없습니다. 2D Lit/커스텀 머티리얼의 조명·효과는 조각에 복제하지 않습니다. 전환 중 SpriteRenderer의 flip과 색은 시작 시 값을 사용합니다. Sorting Layer / Order와 무기 Transform은 계속 따릅니다. 렌더러와 머티리얼 설정이 누락되거나 지원하지 않는 Draw Mode/Mask 설정이면 경고 후 즉시 교체합니다.
