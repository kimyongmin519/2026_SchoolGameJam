# 새 보스 스킬 연결

## 공통 구성

- 기존 Boss의 자식 Skills 오브젝트에 `BossBouncingShotSkill`, `BossWordBarrageSkill`, `BossHalfArenaSweepSkill`을 붙입니다.
- `BossSkillModule`의 Skills 목록에 세 컴포넌트를 등록합니다. 목록이 비어 있으면 초기화할 때 자식 스킬을 자동으로 찾습니다.
- 보스의 일반 모듈 자식에 `BossArenaModule`을 붙여 Center(월드 좌표), Size(가로·세로)를 지정합니다. 보스가 이동해도 영역은 고정됩니다.
- Visual의 Animator와 같은 오브젝트에 `BossRenderer`, `AgentTrigger`를 붙입니다.
- 각 스킬의 Preparation State에 준비 애니메이션의 Animator 상태 이름을 지정합니다(예: `Base Layer.WordPrepare`). 애니메이션 클립과 상태는 직접 연결합니다.
- 각 준비 클립에서 실제 공격을 시작할 프레임에 `AttackEventTrigger` 이벤트를 넣습니다. 고정 Windup 값은 이 세 스킬에서 사용하지 않습니다.
- 애니메이션 종료는 BossRenderer가 감지합니다. 필요하면 클립에 `AnimationEndTrigger`도 넣을 수 있습니다. 공격 이벤트 뒤에 배치합니다.
- 공격 이벤트는 스킬 실행당 한 번만 소비합니다. 이벤트가 없는 클립은 종료 시 경고와 함께 취소됩니다.
- 스킬은 패턴과 준비 애니메이션이 모두 끝나면 종료됩니다. 사망·기절·비활성화로 취소되면 구독과 공격 예고, 스윙 오브젝트를 정리합니다. 이미 발사된 투사체는 각자의 수명까지 남습니다.
- Cooldown, Recovery는 기존 BossSkill 설정을 사용합니다. 이 세 패턴은 타깃과의 거리와 관계없이 사용할 수 있습니다.
- 바운스 투사체와 WordBarrage의 `Phase Two Preparation State`에 2페이즈 Animator 상태를 따로 지정할 수 있습니다. 2페이즈 상태가 비어 있으면 기존 Preparation State를 사용합니다. 새 상태의 클립에도 `AttackEventTrigger`를 넣습니다. HalfArenaSweep은 방향별 준비 상태를 사용합니다.

## 플레이어 방향 반사탄

`BossBouncingShotSkill`의 Projectile Prefab에 공용 `Projectile` 프리팹을 지정합니다. Fire Point는 선택 사항이며 미지정 시 보스 중심입니다. 공격 이벤트 시점의 플레이어 위치를 향해 한 발 발사합니다.

프리팹에 Rigidbody2D와 Collider2D가 필요합니다. Projectile의 Wall Layers에 벽, Damage Layers에 플레이어를 지정합니다. Wall Bounces는 -1이면 무제한, 0이면 벽에서 소멸, 양수이면 해당 횟수까지 반사합니다. Speed, Damage, Knockback, Lifetime은 투사체 프리팹에서 설정합니다. 기존 투사체의 기본 반사 횟수는 0이므로 기존 동작을 유지합니다.

## 오른쪽에서 왼쪽으로 단어 발사

단어 투사체 프리팹 루트에 `Projectile`, `Rigidbody2D`, `BoxCollider2D`, `WordProjectileVisual`을 붙입니다. BoxCollider2D의 크기는 단어의 표시 크기에 맞게 조정됩니다. 추가 피해 콜라이더는 붙이지 않습니다.

`BossWordBarrageSkill`의 Projectile Prefab에 이 프리팹을 지정하고 Words에 원하는 문자열을 넣습니다. 공백뿐인 항목은 제외합니다. 매 발사마다 목록에서 독립적으로 선택하므로 같은 단어가 연속으로 나올 수 있습니다. Count, Interval, Vertical Padding으로 개수·생성 간격·위아래 여백을 조절합니다. 첫 단어는 AttackEventTrigger 직후 생성합니다.

준비 모션이 끝나면 WordBarrage의 단어 생성은 독립적으로 계속됩니다. Concurrent Skill Delay(기본 0.5초)가 지난 뒤부터 AreaSweep 또는 Phase Two Clap 중 하나씩 기존 쿨다운·순환 순서에 따라 실행할 수 있습니다. 두 모션은 서로 겹치지 않으며, 단어 생성이 끝날 때까지 바운스 투사체 등 다른 스킬은 선택하지 않습니다. WordBarrage 종료는 진행 중인 다른 모션을 끊지 않습니다. 기절·사망·비활성화·페이즈 전환은 독립 생성도 함께 취소합니다.

전투 영역 오른쪽 끝과 카메라 오른쪽 끝 중 더 먼 위치에 Spawn Offset을 더하고, 단어의 왼쪽 끝이 그 바깥에 오도록 생성합니다. 긴 문장도 생성 순간 화면에 보이지 않습니다. Spawn Camera 미지정 시 Main Camera를 사용합니다. Y는 기존 전투 영역 내에서 랜덤입니다.

각 단어는 Initial Speed(기본 2)로 출발하고 Acceleration(기본 6)만큼 매초 가속하여 Maximum Speed(기본 22)까지 빨라집니다. 이 값은 WordBarrage에서 발사한 투사체에만 적용합니다. 화면 밖에서 출발하는 긴 문장도 왼쪽까지 지나갈 수 있도록 계산한 비행 시간에 맞춰 최소 수명을 확보합니다. 피해량은 투사체 프리팹 설정을 사용합니다. WordProjectile의 Wall Layers는 0으로 두어 오른쪽 외벽을 통과해 들어오도록 하고, Damage Layers에는 플레이어를 지정합니다.

WordProjectileVisual에서 Font, Color, Height, Maximum Width, 정렬 레이어를 지정합니다. Font가 없으면 OS 한글 폰트를 사용하며, 배포 환경에 맞는 폰트를 지정하는 것을 권장합니다. 플레이어의 단어 인벤토리와는 독립적인 공격입니다.

## 반쪽 범위 휘두르기

보스의 모듈 자식에 `AttackRangeIndicatorModule`을 붙입니다. 준비 시작 시 전투 영역의 왼쪽/오른쪽 중 하나를 무작위로 선택하고 해당 반쪽을 붉은 사각형으로 예고합니다. 색·투명도·표시 속도는 범위 표시 모듈에서 설정합니다.

HalfArenaSweep은 `Left Preparation State`와 `Right Preparation State`에 서로 다른 Animator 상태 이름을 지정합니다. 공통 Preparation State 대신 이 두 값을 사용하며 둘 다 지정해야 스킬을 사용할 수 있습니다. 공격 방향을 먼저 선택한 뒤 그 방향의 준비 애니메이션을 재생하므로 예고 영역·애니메이션·피해 방향이 일치합니다. 두 클립 각각에 `AttackEventTrigger`를 넣어 공격 시점을 정합니다.

2페이즈에서는 `Phase Two Left Preparation State`와 `Phase Two Right Preparation State`로 방향별 모션을 따로 지정할 수 있습니다. 비워 둔 방향은 해당 방향의 기본 상태를 사용합니다. 공통 Phase Two Preparation State 대신 이 두 필드를 사용하며, 2페이즈 클립에도 `AttackEventTrigger`가 필요합니다.

NerdBoss의 전투 영역은 실제 벽 안쪽 크기인 24.4×13.5로 설정했습니다. 예고와 피해 판정 모두 이 전체 영역의 왼쪽/오른쪽 절반을 사용하므로 바닥부터 천장까지 덮습니다. 맵을 바꾸면 BossArenaModule의 Center와 Size를 함께 조절합니다.

공격 이벤트에서 예고를 숨기고 Finger를 너드에 부착해 휘두릅니다. Swing Anchor는 부착할 Transform이며 미지정 시 보스 루트를 사용합니다. Swing Anchor Offset은 해당 Transform 기준의 위치 보정입니다. Visual Pivot은 스프라이트 영역 내 정규화한 회전축으로, 기본 (0, 0.5)는 왼쪽 전완 끝 중앙을 뜻합니다. 스프라이트 원본 피벗을 바꾸지 않고 그 지점을 너드에 고정하며 보스 이동을 따라갑니다.

Swing Duration, Start Angle, End Angle로 움직임을 조절하고 Swing Easing의 AnimationCurve로 가속·감속·반동을 편집합니다. 오른쪽 스윙을 기준으로 왼쪽 스윙은 좌우 대칭입니다. Fit Visual To Area가 켜져 있으면 선택 영역의 먼 모서리까지 닿도록 필요한 경우 Finger를 늘립니다. Reach Padding은 끝부분 여유 길이입니다. 피해 판정은 비주얼 크기와 관계없이 예고한 반쪽 전체입니다.

Hit Progress(기본 0.5)에 도달하면 예고한 반쪽 전체에 한 번 피해를 줍니다. 피해 범위는 스윙 비주얼의 콜라이더와 별개로 예고 영역에 고정됩니다. Damage Layers에 플레이어 레이어를 반드시 지정합니다. 대상에 콜라이더가 여러 개 있어도 피해는 한 번만 줍니다.
