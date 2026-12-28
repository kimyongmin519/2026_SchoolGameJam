# 플레이어 대시

- 방향키 또는 WASD로 이동하면서 왼쪽/오른쪽 Shift를 누르면 현재 입력을 8방향으로 맞춰 대시합니다.
- 정지 중이거나 이미 대시 중이거나 쿨다운 중이면 사용하지 않습니다. 실패 시 쿨다운을 소비하지 않습니다.
- 대시가 시작되면 방향이 고정됩니다. 종료 후 현재 이동 입력으로 일반 이동을 재개합니다.
- `Player.prefab > Movement > PlayerDashSkill`에서 거리(기본 3), 지속 시간(0.15초), 쿨다운(1초)을 조절합니다. 쿨다운은 사용 시점부터 게임 시간으로 계산합니다.
- 이동 모듈이 대시 이동을 처리하며, 일반 이동과 중복 적용하지 않습니다. 기존 이동과 동일하게 Transform을 사용합니다.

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
