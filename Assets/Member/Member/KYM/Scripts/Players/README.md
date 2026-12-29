# 플레이어 대시

플레이어가 피해를 받으면 `HealthModule > Hit Invulnerability Duration`(프리팹 기본 0.8초) 동안
추가 피해와 그에 따른 넉백을 무시합니다. 무적시간 중 무시된 공격은 시간을 연장하지 않습니다.
이 시간 동안 Visual의 몸 SpriteRenderer와 외곽선이 깜박이며,
`PlayerRenderer > Hit Blink Interval`(기본 0.08초)로 깜박임 간격을 조절합니다.
무적시간 종료·사망·비활성화·체력 초기화 시 원래 표시 상태로 돌아옵니다.
일시 정지 중에는 무적시간과 깜박임도 정지합니다. 다른 체력 모듈의 무적시간 기본값은 0입니다.

- 방향키 또는 WASD로 이동하면서 왼쪽/오른쪽 Shift를 누르면 현재 이동 입력을 8방향으로 맞춰 대시합니다.
- 정지 중이거나 이미 대시 중이거나 쿨다운 중이면 사용하지 않습니다. 실패 시 쿨다운을 소비하지 않습니다.
- 대시가 시작되면 방향이 고정됩니다. 종료 후 현재 이동 입력으로 일반 이동을 재개합니다.
- `Player.prefab > Movement > PlayerDashSkill`에서 거리(기본 3), 지속 시간(0.15초), 쿨다운(1초)을 조절합니다. 쿨다운은 사용 시점부터 게임 시간으로 계산합니다.
- 이동 모듈이 일반 이동과 대시를 `FixedUpdate`에서 플레이어 루트의 `Rigidbody2D.linearVelocity`로 처리합니다. 대시 중에는 일반 이동을 중복 적용하지 않습니다.
- 플레이어 Rigidbody2D는 Dynamic, 중력 0, 회전 고정이며 프리팹에는 보간과 연속 충돌 감지를 설정했습니다. 벽 충돌은 기존 CircleCollider2D와 물리 엔진에서 처리합니다.
- 마지막 대시 물리 스텝의 속도를 남은 시간만큼 줄여 설정한 거리를 유지합니다. 이동 입력 해제 및 비활성화 시 속도를 초기화합니다.

## 대시 트레일

`Player.prefab > Visual > DashTrail`의 `PlayerDashTrail` 모듈이 이동 모듈의 `DashStarted`/`DashFinished`를 구독합니다. 대시 중에만 흰색 선을 생성하며, 종료 뒤 남은 선은 0.18초 동안 사라집니다. 일반 이동과 실패한 대시 요청에는 생성하지 않습니다. 물리 이동의 마지막 지점까지 기록한 뒤 방출을 종료합니다. 재대시와 비활성화 시 이전 경로를 지워 멀리 떨어진 두 위치가 선으로 연결되는 것을 방지합니다.

`Lifetime`, `Width`, `Color`로 잔광 유지 시간·폭·색을 조절합니다. `TrailRenderer`는 모듈 초기화 시 한 번 생성하고 재사용합니다. 플레이어 본체보다 한 단계 뒤에 그리며 기존 흰색 이펙트 머티리얼을 공유합니다.

## UI 연결

`PlayerController.DashSkill` 또는 `GetModule<PlayerDashSkill>()`로 스킬을 얻습니다. 공통 UI는 `IPlayerSkill`로 연결할 수 있습니다.

```csharp
IPlayerSkill skill = player.DashSkill;
// UI 활성화 시 초기 상태를 한 번 읽고 StateChanged를 구독합니다.
// UI 비활성화 시 같은 핸들러를 해제합니다.
skill.StateChanged += Refresh;
```

`Refresh`에서 `CanUse`, `IsActive`, `CooldownRemaining`, `CooldownDuration`, `CooldownNormalized`를 읽습니다. `CooldownNormalized`는 남은 시간의 비율로, 사용 직후 1에서 준비 완료 시 0으로 내려갑니다. 정지 상태에서는 쿨다운이 끝나도 `CanUse`가 false입니다.

UI 버튼으로 사용할 때는 `TryUse()`를 호출합니다. 스킬이나 컨트롤러가 비활성화되면 진행 중인 대시가 취소되며 쿨다운은 유지됩니다. `Cancel()`로 직접 취소할 수도 있습니다.
