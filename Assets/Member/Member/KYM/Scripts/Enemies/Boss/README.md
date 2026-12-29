# Boss 설정

`Boss : Agent`는 XY 평면에서 동작하는 탑뷰 보스다. 기존 Agent와 일반 적 코드는 변경하지 않는다.

## 오브젝트 구성

```text
Boss (Boss, Rigidbody2D, Collider2D)
├─ Modules (HealthModule, BossSkillModule, BossChaseMovement)
└─ Skills
   ├─ AreaAttack (BossAreaAttackSkill)
   └─ Dash (BossDashSkill)
```

- Rigidbody2D는 Dynamic으로 설정한다. 중력 0과 회전 고정은 Boss가 적용한다. 빠른 돌진에는 Continuous 충돌 감지를 권장한다.
- 이동 모듈은 보스마다 **하나만** 붙인다. `BossChaseMovement`는 대상에게 접근하고, `BossOrbitMovement`는 일정 반경을 유지하며 공전한다. 정지형 보스는 이동 속도를 0으로 설정할 수 있다.
- HealthModule과 BossSkillModule도 보스마다 하나씩 사용한다. ModuleOwner는 동일한 구체 타입의 IModule을 중복 등록할 수 없다.
- BossSkillModule의 Skills에 사용할 스킬을 순서대로 연결한다. 목록이 비어 있으면 초기화 때 자식의 BossSkill을 수집한다. 스킬은 IModule이 아니므로 동일 타입을 여러 개 붙이고 각각 다른 값을 설정해도 된다.
- Boss의 Target을 직접 지정하거나 `SetTarget()`을 호출한다. 자동 탐색을 켜면 유효한 대상이 없을 때 Player 태그로 탐색한다. 대상의 Health가 사망하거나 오브젝트가 비활성화되면 공격을 취소한다.
- 스킬 사용 거리는 보스와 대상 중심 사이의 거리다. 추적 정지 거리는 최소 한 스킬의 사용 범위 안에 두어야 한다. 범위 공격의 Radius는 실제 피격 반경이며 Maximum Range와 별도로 설정한다.
- Damage Layers를 플레이어의 피격 레이어로 지정한다. 기본값은 모든 레이어이며 보스 자신의 자식 콜라이더는 항상 제외한다. 같은 대상의 여러 콜라이더는 스킬 한 번에 한 번만 피해를 받는다.

## FSM과 스킬

`Idle → Move / Skill → Recovery → 다음 행동`으로 전환한다. 사망하면 모든 상태에서 Death로 전환해 스킬과 이동을 중지한다. 사망 모션과 스프라이트 파편 연출이 모두 끝나면 보스 루트 오브젝트를 삭제한다. 보상은 기존 사망 이벤트 구독자가 처리할 수 있다.

Death 진입 시 BossRenderer의 **Death State**(기본 `Base Layer.SpikeDie`)를 한 번 재생한다. SpikeBoss에는 기존 `SpikeBoss_Die` 스프라이트 5장을 6fps로 재생하는 SpikeDie 클립과 Animator 상태를 연결했다. 사망 시 펀치·바운스·2페이즈 흔들림도 멈추고, 모션 종료 후에는 Idle로 복귀하지 않고 마지막 스프라이트를 파편으로 분리한다. `RestartBattle()`로 전투를 재시작하면 Animator 속도를 복원하고 Idle로 돌아간다. 다른 보스는 자신의 Animator Controller에 준비한 사망 상태 경로를 Death State에 지정한다.

사망 모션이 끝나면 Visual의 **BossSpriteShatter**가 현재 스프라이트의 메시와 UV를 잘라 원래 그림·색상·좌우 반전·정렬 순서를 유지한 파편을 만든다. 원본 SpriteRenderer를 숨기고 파편이 퍼지며 서서히 투명해진다. **Fragment Pixels**(기본 4)로 조각 크기, **Duration**(기본 1.1초)으로 소멸 시간, **Spread**로 퍼지는 거리, **Fade Start**로 페이드 시작 시점을 조절한다. 텍스처를 CPU로 읽거나 복제하지 않으며 기존 파티클용 투명 머티리얼을 재사용한다. 모든 파편이 사라지면 보스 루트와 임시 메시를 삭제한다. 연출 도중 전투 재시작·비활성화 시에는 파편과 완료 구독을 정리하고 원래 스프라이트 표시 상태를 복원한다. 이전 네모 폭발 프리팹과 풀 등록은 제거했다.

보스의 일반 접촉은 피해를 주지 않는다. 실행 중인 스킬이 `BossPlayerChargeSkill`일 때만 준비·돌진·2타 준비 중 접촉에 해당 스킬의 **Damage / Knockback / Damage Layers**를 적용한다. 이미 접촉한 상태에서 준비를 시작해도 Collision Stay로 판정한다. 각 준비 구간과 각 돌진에서 같은 대상은 한 번만 맞으며, 실제 돌진의 Cast 판정과 접촉 판정은 피해 대상 기록을 공유해 중복 피해를 막는다. 이동·Idle·버스트·회복·스턴·페이즈 전환·사망 중에는 접촉 피해가 없다.

매 선택 시 목록의 다음 순서부터 검사해 활성화·사거리·쿨타임 조건을 만족하는 첫 스킬을 사용한다. 준비된 스킬이 없으면 이동한다. 스킬이 0개인 보스도 이동할 수 있다.

스킬은 Windup(예고) 이후 실행하고 Duration 동안 유지한 다음 Recovery 동안 쉰다. Cooldown은 스킬 시작 시점부터 흐르며 취소되어도 유지된다. 예고 중에는 이동을 멈춘다. 범위 공격은 예고가 끝날 때 한 번 판정하고, 돌진은 그 시점의 대상 방향을 고정해 Duration 동안 이동하며 접촉 피해를 판정한다.

새 이동은 `BossMovementModule.Move()`를 구현한다. 새 스킬은 `BossSkill`을 상속해 `OnExecute()`를 구현하고, 필요하면 `CanExecute()`, `OnStarted()`, `OnActiveTick()`, `OnStopped()`를 재정의한다. OnStopped는 정상 종료와 취소 모두 호출되므로 생성한 지속 효과를 여기서 정리한다. OnDisable을 재정의하면 base.OnDisable()도 호출해야 한다.

스킬 초기화와 전투 재시작은 `InitialCooldown`을 적용한다(기본값 0). 스킬별 사거리 판단은 `IsTargetInRange()`, 쿨타임 진행 여부는 `ShouldTickCooldown`으로 변경할 수 있다. 기존 범위 공격과 돌진은 즉시 준비되며 기존 사거리·쿨타임 동작을 유지한다.

`Boss.StateChanged`, `BossSkillModule.SkillStarted`, `SkillFinished`를 구독해 연출을 연결할 수 있다. SkillFinished는 정상 완료와 실행 중 조건 상실에 따른 종료를 알리며, `CancelCurrent()`의 명시적 취소는 알리지 않는다. Boss의 Event Channel에 채널을 지정하면 `BossStateChangedEvent`도 전달한다. 애니메이션 에셋은 자동 생성하지 않는다.

Event Channel은 선택 사항이며 AI 동작에는 필요하지 않다. 프로젝트 창에서 Create → Lib → EventChannel로 GameEventChannelSO 에셋(예: BossEventChannel)을 만들어 연결한다. UI·사망 연출 등 수신 측에서 같은 채널의 BossStateChangedEvent를 구독한다. 여러 보스가 채널을 공유하면 이벤트의 Boss 필드로 발신자를 구분한다.

스파이크 프리팹은 공용 `KYM.CombatSystem.Projectile`을 사용한다. 다른 공격에도 같은 컴포넌트를 사용하고 `Launch(발사자 루트 Transform, 방향)`으로 발사할 수 있다. 자세한 사용법은 `Scripts/CombatSystem/Projectile.md`를 참고한다.

비활성화하면 실행 중인 동작을 취소한다. 다시 켜도 체력·쿨타임은 유지한다. 풀 재사용 등 새 전투를 시작하려면 Health.ResetHealth() 후, 활성 상태에서 Boss.RestartBattle()을 호출한다.

## 리플렉트 이동 + 무작위 12방향 스파이크

```text
Boss (Boss, Rigidbody2D, CircleCollider2D 또는 BoxCollider2D)
├─ Modules (HealthModule, BossSkillModule, BossReflectMovement)
└─ Skills (BossSpikeBurstSkill)
```

1. 기존 이동 모듈을 제거하고 `BossReflectMovement` 하나를 Modules에 붙인다. Initial Direction과 Speed를 설정한다. 초기 방향은 자동 정규화하며 0이면 오른쪽으로 이동한다.
2. 벽 전용 레이어를 만들고 벽의 비트리거 Collider2D에 적용한다. 이동 모듈의 Wall Layers에 해당 레이어를 지정한다. Rigidbody2D는 Dynamic으로 두며 빠른 이동에는 Continuous를 권장한다. 이동 모듈은 실제 보스 콜라이더를 진행 방향으로 검사해 벽 법선으로 반사한다. 트리거와 선택하지 않은 레이어는 반사하지 않는다.
3. BossSkillModule의 Skills에 `BossSpikeBurstSkill`을 연결한다. Spike Prefab에는 `03.GameAssets/Prefabs/Boss/BossSpike.prefab`을 연결한다. 프리팹이 없으면 기존 스파이크 외형을 가진 프리팹에 공용 Projectile을 붙여 구성한다. 기본 외형은 오른쪽을 향하는 삼각형 스파이크이며 원하는 스프라이트로 교체할 수 있다.
4. Minimum Flight Time / Maximum Flight Time이 실제 **비행 시간**의 무작위 간격이다(기본 2~5초). 첫 발사 전에도 간격을 기다리며, 정지·발사·회복 중에는 타이머가 줄어들지 않는다. 발사를 마치거나 취소하면 새 간격을 뽑는다. 이 스킬은 기본 Cooldown과 Minimum/Maximum Range 대신 무작위 비행 간격을 사용하고, 유효한 대상이 있으면 거리와 무관하게 발사한다.
5. Windup 동안 정지한 뒤 30도 간격으로 정확히 12발을 동시에 발사한다. Angle Offset은 12방향 전체의 시작 각도다. Duration과 Recovery까지 끝나면 멈추기 전 반사 방향으로 이동을 재개한다. 기본 정지 시간은 Windup 0.4초 + Duration 0.2초 + Recovery 0.5초다. 발사 직후 바로 재개하려면 Duration/Recovery를 0으로 설정한다.
6. 스파이크 프리팹의 Speed / Damage / Knockback / Lifetime을 조절한다. Damage Layers는 플레이어 피격 레이어, Wall Layers는 벽 레이어로 설정한다. 두 레이어 용도는 분리한다. 스파이크는 보스 자신과 다른 스파이크를 무시하며, 처음 만난 피격 대상이나 벽에서 소멸한다. 이동 경로를 검사해 빠른 스파이크가 얇은 벽 뒤의 대상을 맞히는 일을 막는다. 이미 발사된 스파이크는 보스와 독립적으로 수명까지 유지된다.

`BossReflectMovement.Reflected`는 반사 후 방향을, `BossSpikeBurstSkill.BurstFired`는 발사 완료를 알린다. 전투 재시작 시 새 비행 간격을 적용한다. 이동 방향까지 다시 지정하려면 `BossReflectMovement.SetDirection()`을 호출한다.

`SpikeBoss.prefab`의 Visual에는 BossRenderer를 붙인다. 버스트의 Animation State와 Punch 설정은 BossSpikeBurstSkill에서 지정한다. 스킬이 애니메이션 재생과 스케일 펀치 수치를 렌더러에 전달한다. 렌더러는 Animator.Play 및 DOTween 재생·복원만 담당한다.

BossReflectMovement가 Reflection Bounce 설정을 소유하고 반사 시 렌더러의 Bounce(direction, settings)를 호출한다. 렌더러는 이동 이벤트를 직접 구독하지 않는다. 시각용 Bounce Pivot을 사용해 본체·콜라이더 크기를 유지하고, 완료 또는 비활성화 시 원래 스케일로 복원한다.

## 이징 공격 예고와 플레이어 돌진

보스의 Visual 자식에 `KYM.CombatSystem.AttackRangeIndicatorModule`을 하나 추가한다. 모듈은 월드 좌표로 예고를 그리므로 보스의 회전·스케일에 의해 방향이 틀어지지 않는다. Color(기본 빨강), Opacity(기본 0.35), Reveal Duration(기본 0.25초), Easing 커브와 Sorting Layer/Order를 설정한다. 모든 예고는 시작 지점에서 목표 지점으로 길이와 투명도가 함께 이징된다. 스파이크는 발사 시 숨기고 돌진은 실행 중에도 남은 범위를 표시한다. 취소·사망·비활성화 시에는 즉시 숨긴다. 모듈이 없으면 공격은 실행되지만 예고는 표시되지 않는다.

`Show(공격 지점, 목표 지점 목록, 폭)`으로 하나 또는 여러 방향의 예고를 표시하고, `SetRay(인덱스, 시작, 목표)`로 이징 시간을 초기화하지 않고 추적 목표를 바꾼다. `Hide()`로 전체를 숨긴다. Reveal Duration은 각 스킬의 Windup보다 짧게 설정하면 공격 전에 전체 범위가 표시된다.

스파이크 버스트는 Windup에 12방향을 표시한다. Range Length와 Range Width를 조절하며, 투사체의 Wall Layers로 예고가 벽 뒤로 뻗지 않도록 자른다. 예고 각도와 실제 발사 각도는 같은 값을 사용한다.

`BossPlayerChargeSkill`을 Skills 자식에 붙이고 BossSkillModule의 목록에 추가한다. 기존 BossDashSkill은 유지하며, 이 새 스킬이 추적 예고·벽 스턴을 담당한다.

- Preparation Time(기본 2초) 동안 플레이어 방향을 추적하며 반대 방향으로 Retreat Speed(기본 초당 0.6)만큼 물러난다. Z축 회전은 Start Spin Speed(기본 초당 90도)에서 Maximum Spin Speed(기본 초당 1080도)까지 점점 빨라진다. 후퇴 경로에 벽이 있으면 물러나기만 멈추고 준비는 계속한다. 마지막 Lock Before Dash(기본 0.15초)에 방향을 고정하며, 이후 플레이어가 이동해도 돌진 방향은 바뀌지 않는다. 이 스킬의 준비 시간은 상속된 Windup 대신 Preparation Time으로 설정한다.
- Charge Speed(기본 20), Charge Distance(벽을 찾지 못했을 때만 사용할 거리, 기본 8), 예고 Range Width, Wall Layers, Wall Stun Duration(기본 1.5초)을 조절한다. 충돌 판정은 보스 Rigidbody2D에 연결된 콜라이더로 검사한다. 예고 폭은 보스 콜라이더 폭에 맞춘다.
- Damage / Knockback / Damage Layers는 스킬에서 설정한다. Radius는 이 스킬에서 사용하지 않으며 실제 보스 모양으로 경로를 검사한다. 대상에게 명중해도 한 번 피해만 주고 그대로 벽까지 돌진한다. 돌진 중 해당 대상과의 물리 충돌을 임시로 무시하고 종료 시 원래대로 복구한다. 대상이 사망하거나 사라져도 이미 시작한 돌진은 유지하며, 벽에 충돌하면 스턴에 들어간다. 벽이 먼저 있으면 뒤의 대상에게 피해를 주지 않는다. 후퇴·회전 준비 중에는 돌진 피해나 벽 충돌 스턴을 적용하지 않는다.
- 기존 Cooldown/사거리/Duration 대신 Minimum/Maximum Flight Time(기본 4~7초)과 벽까지의 거리/Speed로 돌진 시간을 정한다. 벽이 없을 때만 Charge Distance로 제한한다. 이동 중에만 무작위 대기 시간이 흐른다. 버스트와 각자 준비 시간을 가지며 둘 다 준비되면 목록 순서로 사용한다.
- 벽에 충돌하면 돌진을 취소하고 FSM Stun 상태로 들어간다. 스턴 중 이동·스킬을 멈추고 시간이 지나면 AI로 복귀한다. 사망은 스턴을 중단한다. `Boss.Stun(초)`로 외부에서도 스턴을 적용할 수 있고, 중복 적용은 남은 시간을 짧게 만들지 않는다. Stun 전환도 기존 BossStateChangedEvent로 전달한다.

검증은 런타임 프로젝트의 Editor 폴더를 추가하지 않고 Temp/BossTelegraphVerification 격리 프로젝트에서 수행한다. 기존 보스·투사체와 함께 이징·투명도·추적·방향 고정·벽 충돌·스턴·피해 중복 방지·예고 정리를 확인한다.

## 기존 검증

격리 프로젝트의 BossVerification은 타깃 부재, 이동, 스킬 순환, 피해 중복 방지, 대상 상실, 회복, 사망 중단, 재사용을 확인한다. 임시 씬을 사용하며 실제 게임 씬은 저장하거나 수정하지 않는다.

격리 프로젝트의 BossReflectSpikeVerification은 반복 반사·모서리·레이어 필터·무작위 비행 간격·12방향 균등 발사·정지 후 방향 보존·사망 취소·투사체 피해·벽 차단·수명을 확인한다. 다른 씬의 물리는 진행하지 않는다.

돌진 빨간 예고는 플레이어 위치와 무관하게 진행 방향의 벽 표면까지 표시한다. 실제 돌진은 보스 콜라이더가 벽에 닿는 거리까지 진행한다. Wall Layers에 경기장 벽 레이어를 지정해야 벽 탐색과 스턴이 동작한다.

돌진 시작 시에도 빨간 범위를 숨기지 않고 현재 보스 위치에서 벽까지 남은 경로를 표시한다. 벽 충돌, 돌진 종료 또는 취소 시 범위를 숨긴다.

### 돌진 회전과 카메라 쉐이크
돌진 실행 중에도 Charge Spin Speed(기본 초당 1440도)로 Z축 회전한다. BossReflectMovement의 Reflection Shake는 기본 0.08초, 위치 진폭 0.035, 회전 진폭 0.2도의 작은 반사 효과다. BossPlayerChargeSkill의 Impact Shake는 기본 0.28초, 위치 진폭 0.22, 회전 진폭 2도의 큰 효과이며 플레이어 명중과 벽 충돌 때 재생한다. 각 컴포넌트에서 강도·시간·주파수를 조절할 수 있다. 두 컴포넌트의 Screen Feedback Channel에는 카메라의 CameraShakeManager가 구독하는 ScreenFeedbackChannel.asset을 연결한다. BossReflectMover와 SpikeBoss 프리팹에는 기존 채널을 연결해 두었다.

### 부드러운 돌진 가속과 큰 충돌 바운스
BossPlayerChargeSkill의 Start Charge Speed에서 Charge Speed까지 Acceleration Time 동안 부드럽게 가속한다. 충돌 바운스 값은 같은 스킬의 Impact Bounce에서 조절한다. BossRenderer는 전달받은 수치로 시각용 피벗만 크게 바운싱하며, 일반 반사 바운스와 독립적으로 재사용할 수 있다.

## 연출 책임과 2페이즈

| 설정 | 소유 컴포넌트 |
| --- | --- |
| 버스트 펀치 Strength/Duration/Vibrato/Elasticity | BossSpikeBurstSkill → Punch |
| 일반 반사 바운스 | BossReflectMovement → Reflection Bounce |
| 돌진 충돌 바운스 | BossPlayerChargeSkill → Impact Bounce |
| 체력 기준·전환 애니메이션·페이즈 상태 | BossPhaseModule |

BossRenderer는 효과 수치나 특정 이동 모듈을 보관하지 않는다. Punch(settings), Bounce(direction, settings), Play(stateName)로 전달받은 연출만 실행하고 복원한다. 기존 SpikeBoss 프리팹의 연출 값은 각 소유 컴포넌트로 옮겼다.

SpikeBoss 프리팹의 Phases 자식에 BossPhaseModule을 추가했다. Phase Two Health Ratio가 기본 0.5이므로 최대 체력의 50% 이하가 되면 한 번만 2페이즈로 진입한다. 진행 중 공격과 예고를 취소하고 FSM PhaseTransition에서 이동을 멈춘 뒤 Transition Animation을 한 사이클 재생한다. 기본값은 현재 존재하는 Base Layer.SpikeBurst이며, 새 클립을 임의 생성하지 않았다. 전용 애니메이션이 준비되면 Animator의 상태 경로로 변경한다. 전환 연출에 문제가 생기더라도 Transition Timeout(기본 5초)이 지나면 AI가 복귀한다. 사망은 전환을 취소하며, Boss.RestartBattle()은 1페이즈로 초기화한다.

2페이즈 스파이크 버스트는 첫 12발을 기존 방향으로 발사한 뒤, 첫 버스트 애니메이션이 한 사이클 끝날 때까지 기다린다. 종료 후 Second Burst Angle(기본 15도)만큼 틀어진 2타 모션과 빨간 공격 예고를 함께 시작하고, 그 시점부터 Second Burst Delay(기본 0.3초)가 지나면 다시 12발을 발사한다. 애니메이션 종료를 기다리는 중에는 스킬이 조기 종료되지 않는다. 애니메이션이 없거나 재생할 수 없으면 대기 없이 2타 예고로 진행한다. 한 번의 스킬에 총 24발이며 2타 후 Duration을 유지한 뒤 회복·쿨타임을 적용한다. 취소 시 애니메이션 완료 구독과 예고를 정리한다.

2페이즈 돌진의 총 횟수는 SpikeBoss 프리팹의 BossCharge 자식에 있는 **BossPlayerChargeSkill → 2페이즈 연속 돌진 → Phase Two Charge Count**에서 조절한다. 기본값은 첫 돌진을 포함해 3회이며 최소 1회다. 1페이즈는 1회를 유지한다. 첫 준비 동작과 첫 돌진 이후에는 남은 횟수가 있으면 스턴 대신 새 플레이어 방향으로 빨간 예고를 띄운다. Repeat Warning Time 뒤 후퇴·준비 회전 없이 다음 가속 돌진을 시작한다. 마지막 Lock Before Dash 동안 방향을 고정한다. 각 돌진은 같은 대상에게 각각 한 번 피해를 줄 수 있고, 충돌 무시도 돌진 사이와 종료 시 복구한다. 설정한 마지막 돌진에서 벽에 충돌하면 최종 스턴에 들어간다. 각 충돌의 쉐이크·바운스는 유지한다.

페이즈 전환은 Boss.StateChanged/BossStateChangedEvent의 PhaseTransition으로, 페이즈 변경은 BossPhaseModule.PhaseChanged(int)로 구독할 수 있다. 별도 전투 모듈은 Boss.Phases.CurrentPhase로 현재 페이즈를 조회할 수 있다. BossPhaseModule이 없는 보스는 기존 1페이즈 스킬을 그대로 사용한다.

### 2페이즈 전용 모션과 색상

- Visual의 BossRenderer에서 **Phase Two Idle State**에 2페이즈 Idle 상태 경로를 지정한다. 예: `Base Layer.SpikeIdlePhaseTwo`. 애니메이션 종료·공격 취소·스턴 종료 후에도 이 Idle로 복귀한다.
- BossSpikeBurstSkill의 **Phase Two Animation State**에 2페이즈 버스트 상태 경로를 지정한다. 두 번의 공격 예고 모두 해당 모션을 사용한다. 각 전용 상태를 비워 두면 기존 Idle State / Animation State를 사용한다. 상태는 연결된 Animator Controller에 준비해야 하며, 코드에서 클립이나 상태를 자동 생성하지 않는다.
- BossRenderer의 **Sprite Renderer**에 보스 본체를 연결하고 **Phase Two Color**로 목표 색상을 지정한다. Sprite Renderer를 비우면 Visual 자신 또는 자식의 첫 SpriteRenderer를 찾는다. 기본 목표 색은 흰색이므로 원하는 색으로 변경한다.
- BossPhaseModule의 **Color Blend Duration**(기본 1.5초) 동안 원래 SpriteRenderer 색에서 목표 색으로 서서히 변경한다. 0이면 즉시 변경한다. 전환 애니메이션이 먼저 끝나거나 타임아웃에 도달하면 목표 색으로 확정하며 2페이즈 동안 계속 유지한다. 비활성화 후 다시 활성화해도 색은 유지되고, `Boss.RestartBattle()`로 초기화하면 원래 색상과 1페이즈 Idle로 돌아간다.
