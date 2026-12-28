# 주먹 무기와 연속 펀치

`00.Scenes/TestScene.unity`에서 Play 후 **E키를 누르고 있으면** 마우스 방향으로 연속 펀치가 나갑니다. 키를 놓으면 생성이 멈추고, 이미 나온 펀치와 트레일은 끝까지 재생된 뒤 풀로 돌아갑니다.

## 무기 연결

- 데이터: `03.GameAssets/Weapons/Fist.asset`. 기존 `WeaponDataSO`이며 Skill Type은 `PunchBarrage`입니다. Sprite는 플레이어와 같은 서클입니다.
- 프리팹: `03.GameAssets/Prefabs/FistWeapon.prefab`. `Weapon`, `WeaponFragmentModule`, `PunchBarrageModule`이 함께 있습니다.
- 기존 `WeaponExample.prefab`에도 펀치 모듈과 주먹 데이터 프리로드를 추가했습니다. 초기 무기는 기존 Sword입니다.
- `weapon.ChangeWeapon(fistData)` 또는 기존 `WeaponChangeRequestedEvent`로 장착합니다. 무기 교체와 조각 전환은 기존 시스템을 사용합니다.
- `PlayerInputReader.WeaponSkillHeldChanged` → `PlayerController` → `Weapon.SetSkillHeld` 순서로 입력을 전달합니다. 주먹을 장착했을 때만 연속 펀치가 허용됩니다. 주먹 장착 중 좌클릭 검 애니메이션은 실행하지 않습니다.
- 교체를 시작하면 연타가 멈춥니다. 교체 완료 후 E키를 다시 누르면 새 무기의 스킬을 사용할 수 있습니다.

## 모듈 설정

`PunchBarrageModule`은 무기에 붙입니다. 플레이어 아래에 있으면 `PlayerRenderer`를 찾아 Visual의 +Y를 공격 방향으로 사용합니다. 별도 캐릭터에 사용할 때는 Aim Transform을 지정합니다.

기본값은 준비 시간 0.12초, 생성 기준 간격 0.03초, 간격당 펀치 6개, 펀치 수명 0.25초, 사거리 2.1, 지름 0.32입니다. 약 초당 200개의 주먹이 균등한 시간차로 나와, 러쉬가 진행되면 대략 50개의 주먹과 개별 트레일이 겹쳐 보입니다. 주먹 크기는 지름 기준 ±15% 변화를 줍니다. 각 펀치에는 개별 `TrailRenderer`가 있고 기본 잔상 시간은 0.16초입니다. `PunchTrail.mat`을 지정해야 합니다.

왼손과 오른손은 좌우 대칭 곡선을 따라 바깥으로 크게 휘었다가 같은 전방 목표를 향해 모입니다. 출발 위치, 곡률, 도착 거리와 폭을 여러 레인으로 분산해 두 줄에 겹치지 않게 합니다. 두 펀치가 한 쌍으로 같은 레인 변화를 사용하므로 한쪽으로 치우치지 않습니다. `Spread`는 양손의 출발 간격(중앙에서 한쪽 손까지 거리), `Arc Width`는 바깥으로 휘는 추가 폭이며 기본값은 0.9입니다. `Target Spread`는 전방 도착 영역의 한쪽 폭이며 기본값은 0.5입니다.

더 많이 보이게 하려면 **`Punches Per Interval`을 올립니다**(예: 6 → 8). `Punch Interval`은 생성 기준 간격이며, 실제 펀치 간격은 `Punch Interval / Punches Per Interval`입니다. `Punch Duration`을 늘리면 동시에 남아 있는 펀치가 많아집니다. 테스트 씬에는 간격 0.03초, 수명 0.25초, Spread 0.75가 별도 설정되어 있습니다. 풀 크기는 Play 시작 시 설정값으로 준비하며 최대 512개입니다. 값을 바꾼 뒤 Play를 다시 시작합니다.

`PlayerRenderer`의 `Hand Renderers`에 기본 왼손·오른손 SpriteRenderer를 지정합니다. 테스트 씬에는 두 손을 연결했습니다. 러쉬 중에는 기본 양손과 장착 주먹의 렌더링만 숨깁니다. 손 오브젝트나 Weapon 컴포넌트는 끄지 않으므로 스킬과 조준이 계속 동작합니다. E키를 놓거나 무기를 바꾸거나 비활성화하면, 러쉬 시작 전의 표시 상태로 복구합니다. 원래 숨겨져 있던 손은 계속 숨겨진 상태를 유지합니다.

풀은 초기화 시 준비하며 반복 사용 중 펀치 오브젝트를 생성·파괴하지 않습니다. 모듈/오브젝트 비활성화 시 모든 펀치를 정리합니다. 게임 시간 배율을 따릅니다.

## 명중 연결과 검증

전진 구간의 서클 스윕은 연출용 접촉 이벤트 `PunchHit(Collider2D)`를 발행합니다. 실제 데미지는 별도 OverlapDamageCaster가 Fist 무기 데이터의 범위를 검사해 팀의 IDamagable.TakeDamage로 전달합니다. 기본값은 준비 시간 후 0.1초 간격으로 타격당 1 데미지입니다. Rush Damage Interval과 Attack Damage는 무기 데이터에서 조절하며, 연출용 주먹 수를 늘려도 실제 피해 횟수가 함께 증가하지 않습니다.

`Tools > KYM > Verify Punch Barrage (Play Mode)`는 테스트 씬에서 E키 유지·해제, 기본 손 숨김과 표시 상태 복원, 다수의 겹치는 펀치, 트레일 지오메트리, 반복 명중, 풀 재사용, 무기 교체와 비활성화 정리를 확인합니다. 실행 시 테스트 씬으로 전환하고 완료 후 Play 모드를 종료합니다. 그래픽 장치가 있으면 `Temp/PunchVerification/preview.png`에 화면을 저장합니다.
