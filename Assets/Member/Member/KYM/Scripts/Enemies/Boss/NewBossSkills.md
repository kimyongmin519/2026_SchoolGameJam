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

## 플레이어 방향 반사탄

`BossBouncingShotSkill`의 Projectile Prefab에 공용 `Projectile` 프리팹을 지정합니다. Fire Point는 선택 사항이며 미지정 시 보스 중심입니다. 공격 이벤트 시점의 플레이어 위치를 향해 한 발 발사합니다.

프리팹에 Rigidbody2D와 Collider2D가 필요합니다. Projectile의 Wall Layers에 벽, Damage Layers에 플레이어를 지정합니다. Wall Bounces는 -1이면 무제한, 0이면 벽에서 소멸, 양수이면 해당 횟수까지 반사합니다. Speed, Damage, Knockback, Lifetime은 투사체 프리팹에서 설정합니다. 기존 투사체의 기본 반사 횟수는 0이므로 기존 동작을 유지합니다.

## 오른쪽에서 왼쪽으로 단어 발사

단어 투사체 프리팹 루트에 `Projectile`, `Rigidbody2D`, `BoxCollider2D`, `WordProjectileVisual`을 붙입니다. BoxCollider2D의 크기는 단어의 표시 크기에 맞게 조정됩니다. 추가 피해 콜라이더는 붙이지 않습니다.

`BossWordBarrageSkill`의 Projectile Prefab에 이 프리팹을 지정하고 Words에 원하는 문자열을 넣습니다. 공백뿐인 항목은 제외합니다. 매 발사마다 목록에서 독립적으로 선택하므로 같은 단어가 연속으로 나올 수 있습니다. Count, Interval, Vertical Padding으로 개수·생성 간격·위아래 여백을 조절합니다. 첫 단어는 AttackEventTrigger 직후 생성합니다.

전투 영역 오른쪽 안쪽에서 글자가 벽에 겹치지 않도록 생성하여 왼쪽으로 발사합니다. Y는 영역 내에서 랜덤입니다. Projectile의 Speed, Lifetime을 전투 영역 가로 길이에 맞게 조절합니다. Wall Layers에 실제 벽을, Damage Layers에 플레이어를 지정합니다.

WordProjectileVisual에서 Font, Color, Height, Maximum Width, 정렬 레이어를 지정합니다. Font가 없으면 OS 한글 폰트를 사용하며, 배포 환경에 맞는 폰트를 지정하는 것을 권장합니다. 플레이어의 단어 인벤토리와는 독립적인 공격입니다.

## 반쪽 범위 휘두르기

보스의 모듈 자식에 `AttackRangeIndicatorModule`을 붙입니다. 준비 시작 시 전투 영역의 왼쪽/오른쪽 중 하나를 무작위로 선택하고 해당 반쪽을 붉은 사각형으로 예고합니다. 색·투명도·표시 속도는 범위 표시 모듈에서 설정합니다.

공격 이벤트에서 예고를 숨기고 큰 사각형 오브젝트를 휘두릅니다. Swing Duration, Start Angle, End Angle로 움직임을 조절합니다. Swing Visual Prefab에 나중에 비주얼을 연결할 수 있습니다. 커스텀 프리팹은 자체 크기를 사용하며 선택 영역 중심을 회전축으로 사용합니다.

Hit Progress(기본 0.5)에 도달하면 예고한 반쪽 전체에 한 번 피해를 줍니다. 피해 범위는 스윙 비주얼의 콜라이더와 별개로 예고 영역에 고정됩니다. Damage Layers에 플레이어 레이어를 반드시 지정합니다. 대상에 콜라이더가 여러 개 있어도 피해는 한 번만 줍니다.
