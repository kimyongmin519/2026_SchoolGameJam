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

`Idle → Move / Skill → Recovery → 다음 행동`으로 전환한다. 사망하면 모든 상태에서 Death로 전환해 스킬과 이동을 중지한다. Death에서 자동으로 파괴하거나 풀로 반환하지 않으므로 사망 연출과 보상은 이벤트 구독자가 처리할 수 있다.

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
3. BossSkillModule의 Skills에 `BossSpikeBurstSkill`을 연결한다. Spike Prefab에는 `03.GameAssets/Prefabs/Boss/BossSpike.prefab`을 연결한다. 프리팹이 없으면 `Tools/KYM/Create Boss Spike Prefab`으로 생성할 수 있다. 기본 외형은 오른쪽을 향하는 삼각형 스파이크이며 원하는 스프라이트로 교체할 수 있다.
4. Minimum Flight Time / Maximum Flight Time이 실제 **비행 시간**의 무작위 간격이다(기본 2~5초). 첫 발사 전에도 간격을 기다리며, 정지·발사·회복 중에는 타이머가 줄어들지 않는다. 발사를 마치거나 취소하면 새 간격을 뽑는다. 이 스킬은 기본 Cooldown과 Minimum/Maximum Range 대신 무작위 비행 간격을 사용하고, 유효한 대상이 있으면 거리와 무관하게 발사한다.
5. Windup 동안 정지한 뒤 30도 간격으로 정확히 12발을 동시에 발사한다. Angle Offset은 12방향 전체의 시작 각도다. Duration과 Recovery까지 끝나면 멈추기 전 반사 방향으로 이동을 재개한다. 기본 정지 시간은 Windup 0.4초 + Duration 0.2초 + Recovery 0.5초다. 발사 직후 바로 재개하려면 Duration/Recovery를 0으로 설정한다.
6. 스파이크 프리팹의 Speed / Damage / Knockback / Lifetime을 조절한다. Damage Layers는 플레이어 피격 레이어, Wall Layers는 벽 레이어로 설정한다. 두 레이어 용도는 분리한다. 스파이크는 보스 자신과 다른 스파이크를 무시하며, 처음 만난 피격 대상이나 벽에서 소멸한다. 이동 경로를 검사해 빠른 스파이크가 얇은 벽 뒤의 대상을 맞히는 일을 막는다. 이미 발사된 스파이크는 보스와 독립적으로 수명까지 유지된다.

`BossReflectMovement.Reflected`는 반사 후 방향을, `BossSpikeBurstSkill.BurstFired`는 발사 완료를 알린다. 전투 재시작 시 새 비행 간격을 적용한다. 이동 방향까지 다시 지정하려면 `BossReflectMovement.SetDirection()`을 호출한다.

## 검증

Unity 메뉴 `Tools/KYM/Verify Boss`에서 타깃 부재, 이동, 스킬 순환, 피해 중복 방지, 예고 중 대상 상실, 회복, 사망 중단, 재사용을 검증한다. 저장 경로가 있는 씬을 연 상태에서 실행한다. 임시 씬에서 실행하고 기존 씬은 저장하거나 수정하지 않는다. 새 격리 프로젝트에서 배치 실행하는 경우에만 빈 기본 씬을 Assets/BossVerificationBaseline.unity에 저장한다.

`Tools/KYM/Verify Reflect Spike Boss`는 기존 보스 검증에 더해 반복 반사·모서리·레이어 필터·무작위 비행 간격·12방향 균등 발사·정지 후 방향 보존·사망 취소·투사체 피해·벽 차단·수명을 검증한다. 테스트 중 다른 씬의 물리는 진행하지 않는다.
