# 텍스트 무기

기존 총·칼·망치·창 분류와 스프라이트 무기 교체 시스템을 제거했습니다.
주입받은 문자열 자체를 월드 공간에 표시하고 첫 글자의 끝을 손에 고정해 휘두릅니다.

- `TextWeaponModule`: 텍스트 표시, 길이 제한, 장착 및 휘두르기. Visual의 손 아래에 붙입니다.
- `TextWeaponDamageModule`: 표시된 텍스트의 회전된 사각형으로 피해를 판정합니다. 무기와 같은 오브젝트에 붙입니다.
- `VoiceWeaponCombatModule`: `VoiceWeapon.onStartSound`의 문자열을 그대로 주입합니다. 기존 라벨별 무기 매핑은 필요 없습니다.
- `WordWeaponInventory`: 획득 순서와 현재 장착 단어를 관리합니다. 같은 문자열도 별도 무기로 보관합니다.
- `ThrownWord`: 투척 이동, 피해 판정, 벽 고정 및 근접 회수를 처리합니다.
- `WordThrowModule`: 우클릭 차징, 애니메이션 재생 및 발사 이벤트를 처리합니다. 텍스트 무기와 같은 오브젝트에 붙입니다.
- `WordSwingMeshTrail`: 단어 공격의 메쉬 잔상 컴포넌트입니다. 검기 제거 요청에 따라 `TextWeapon.prefab`에서 비활성화했습니다.
- `PlayerInputReader`: New Input System의 왼쪽 버튼으로 공격, 오른쪽 버튼의 누름·뗌으로 차징·투척을 요청합니다.

`TestScene`의 오른손에 `TextWeapon.prefab`을 연결했습니다. 초기 예시 단어는 `김용민`입니다.
`TextWeaponModule.SetText("김용민")` 또는 `VoiceWeaponCombatModule.InjectText("김용민")`으로
어떤 문자열이든 전달할 수 있습니다. 새 단어는 소지 목록에 추가되어 즉시 장착되며 이전 단어도 보존됩니다.
`SetText`는 획득·장착만 하며 `InjectText`는 기본적으로 장착 후 한 번 공격합니다.
Inspector의 `Attack On Injection`을 끄면 주입 후 클릭으로만 공격합니다.
주입된 단어는 음성이 끝나도 계속 장착되며 빈 문자열을 `SetText`로 전달하면 소지 단어 전체를 비웁니다.
`Words`로 획득 순서의 소지 목록을 읽고 `InventoryChanged`로 소지 목록 변경을 구독할 수 있습니다.

좌클릭을 누르면 입력을 기록하고, `Melee Hold Threshold`(기본 0.25초) 이상 유지했을 때
전용 `MeleeCharge` 클립으로 준비 자세를 재생합니다. 그 전에는 기존 휘두르기를 취소하지 않습니다.
입력 시작 이벤트뿐 아니라 매 프레임 좌클릭의 현재 누름 상태를 확인합니다.
0.25초 이상 유지하면 기존 공격·투척 애니메이션 중에도 현재 판정과 재생 잠금을 종료하고 차징으로 전환합니다.
단어 교체 등으로 차징이 끊겨도 버튼을 계속 누르면 다시 차징에 진입합니다.
콤보 입력 구간에서 누른 뒤 완충 전에 놓으면 기존 다음 평타 단계를 이어갑니다.
차징 클립이 끝나고 `Melee Charge Duration`(최소 유지 시간, 기본 0.25초)도 충족해야 완충됩니다.
완충 전에 놓으면 차징을 취소하고 기존 평타 콤보/주먹 클립으로 공격합니다.
완충 후 놓을 때만 전용 `ChargedMeleeSwing` 클립으로 차징 공격을 합니다. 두 클립은 각각 편집할 수 있습니다.
평타 콤보의 기존 입력 구간은 유지하며 차징 공격은 평타 콤보 단계에 포함하지 않습니다.
차징 공격 피해는 `Charged Melee Damage Multiplier`(기본 2배)를 곱합니다.
차징 공격의 실제 타격 구간에서 무기 판정과 겹치는 `Projectile`을 조준 방향으로 반사합니다.
반사 시 `Owner`가 플레이어 루트로, 대상 레이어가 플레이어 무기의 피해 레이어로 바뀝니다.
기존 속도·피해량·남은 수명은 유지하며, 같은 공격에서 같은 탄을 반복 반사하지 않습니다.
반사된 탄은 플레이어를 제외하고 기존 발사자인 보스도 공격할 수 있습니다.
차징 중 단어 교체·입력 비활성화·취소가 발생하면 공격을 실행하지 않습니다.

우클릭을 누르면 `WordCharge` 애니메이션으로 손과 단어를 뒤로 당기며 차징합니다.
최대 차징 후에도 버튼을 누르는 동안 마지막 준비 자세를 유지합니다.
버튼을 놓으면 `WordThrow` 애니메이션으로 손을 앞으로 뻗고, 0.1초의 `ThrowEventTrigger`에서 단어를 발사합니다.
발사 방향은 버튼을 놓는 시점의 마우스 방향이며, 발사 전에는 단어를 소비하지 않습니다.
발사하면 남은 단어 중 먼저 획득한 단어를 장착합니다.
짧게 클릭하면 기본 피해량·속도로 투척하며, 기본 1초 차징 시 피해량 2배·속도 1.5배로 증가합니다.
`Word Throw Module > Charge Duration`, `Max Damage Multiplier`, `Max Speed Multiplier`로 조절합니다.
중간 차징은 비례 보간하며, 거리·넉백은 기존 값을 사용합니다.
차징과 투척 후딜레이 중에는 근접 공격 및 추가 차징을 시작하지 않습니다.
단어 교체·회수·입력 또는 무기 비활성화 시 진행 중인 차징·투척을 취소합니다.
발사 전 취소하면 단어가 보존됩니다. 일시 정지 중 버튼을 놓으면 차징을 취소하여 입력이 남지 않게 합니다.
`WordThrowModule.IsCharging`, `IsThrowing`, `ChargeNormalized`, `StateChanged`, `ChargeChanged`로 UI를 연결할 수 있습니다.
`TextWeaponModule.TryThrow`는 애니메이션 없는 기본 투척 API이며 플레이어 입력은 차징 모듈로 연결합니다.
투척한 단어는 소지 목록에서 빠지며 이동 경로의 적마다 한 번씩 피해를 줍니다.
보스에 맞으면 최초 투척 피해를 한 번 주고 박힌 위치에서 보스의 이동·회전을 따라갑니다.
회수하기 전까지 `Embedded Tick Interval`(기본 0.5초)마다 평타 피해의
`Embedded Tick Damage Multiplier`(기본 20%)를 넉백 없이 줍니다. 지속 피해에는 투척 차징 배율을 곱하지 않습니다.
단어마다 피해가 독립적으로 누적되며 가까이 가서 회수한 단어는 지속 피해를 즉시 중단합니다.
보스가 죽거나 비활성화되면 지속 피해를 중단하고, 단어는 마지막 월드 위치에 남아 회수할 수 있습니다.
벽과 보스가 같은 이동 경로에 있으면 가까운 충돌을 우선하며 벽 뒤 보스에는 박히지 않습니다.
`Wall Layers`의 비트리거 Collider2D에 닿으면 글자 끝이 살짝 박힌 상태로 정지합니다.
벽 뒤의 대상은 공격하지 않으며, 벽이 없으면 `Throw Max Distance`에서 멈춰 회수할 수 있습니다.
정지한 단어에 `Pickup Radius` 이내로 접근하면 자동 회수하여 즉시 장착합니다.
회수 전 장착 단어는 소지 목록에 남고, 회수한 단어는 새 획득 순서로 목록 끝에 추가됩니다.
투척 직후 0.25초 동안은 회수하지 않으며 일시 정지 중에는 투척·이동·회수를 하지 않습니다.
투사체 피해량·대상 레이어·넉백·트리거 설정은 투척 시점의 피해 모듈 설정을 복사합니다.

소지 단어가 없으면 글자를 숨기고 기존 `RightPunch` / `LeftPunch` 애니메이션으로 번갈아 공격합니다.
주먹은 던질 수 없으며, 피해량은 기존 피해량에 `Fist Damage Multiplier`를 곱합니다.
`Fist Reach`, `Fist Hit Size`로 주먹 판정 범위를 조절합니다. 주먹은 기존 클립을 사용합니다.
기존 음성 인식기는 학습된 라벨을 반환하므로 새 단어를 음성으로 인식하려면 해당 모델에 학습되어 있어야 합니다.
문자열 주입 API에는 라벨 제한이 없습니다.

텍스트 높이와 최대 길이는 무기에서 조절합니다.
글자 자체의 방향은 `Text Weapon Module > Text Rotation`의 Inspector 값으로 설정합니다.
무기 Transform의 대기 회전도 Inspector 값을 사용하며 공격이 끝나면 공격 직전 회전으로 돌아옵니다.
공격은 기존 Sword의 `MeleeAttack1` / `MeleeAttack2`를 순서대로 `PlayerRenderer`에서 재생합니다.
첫 입력은 `SwordSwing`, 다음 입력은 `SwordSwing2`입니다.
끝까지 휘두른 시점의 `ComboWindowOpenTrigger`부터 `AnimationEndTrigger` 전까지
새로 클릭하면 복귀 동작을 끊고 다음 타를 즉시 `Animator.Play()`로 재생합니다.
입력 구간은 현재 1타 0.3초~0.4167초, 2타 0.2833초~0.4167초입니다.
Animation 창에서 각 클립의 `ComboWindowOpenTrigger` 이벤트를 옮겨 시작 시점을 조절합니다.
구간 이전 입력은 예약하지 않으며, 입력 없이 End에 도달하면 콤보가 초기화됩니다.
End 이후의 다음 클릭은 항상 첫 타부터 시작합니다. 별도 콤보 여유 시간은 없습니다.
`RightHand/Weapon` 경로는 기존 클립의 바인딩을 유지하기 위해 보존합니다.
긴 문장은 글자를 자르지 않고 최대 길이에 맞춰 축소하며 줄바꿈은 공백으로 바꿉니다.
리치 텍스트 태그는 해석하지 않고 입력 그대로 표시합니다.
`Font`에 한글 폰트를 지정할 수 있으며 미지정 시 OS의 맑은 고딕 등으로 동적 폰트를 만듭니다.
다른 플랫폼으로 배포할 때는 해당 플랫폼에서 사용할 한글 폰트를 직접 지정합니다.

피해량, 넉백, 대상 레이어, 트리거 포함 여부는 피해 모듈에서 조절합니다.
한 번의 공격에서는 같은 대상의 여러 콜라이더가 겹쳐도 피해가 한 번만 들어갑니다.
자신과 죽은 대상은 제외하며 명중 시 기존 화면 피드백 채널로 이벤트를 보냅니다.
단어를 교체하거나 무기를 비활성화하면 진행 중인 공격은 취소됩니다.
판정은 글자 내부 픽셀 모양이 아닌 전체 텍스트의 사각형 영역을 사용합니다.

이벤트 채널을 통한 장착 요청에는 `TextWeaponRequestedEvent(weapon, text)`를 사용합니다.
장착 변경 시 `TextChanged`와 `TextWeaponChangedEvent`가 발생합니다.
근접 공격의 텍스트는 기존 Sword의 손·무기 회전 곡선을 따라갑니다.
차징과 투척에는 요청에 따라 `WordCharge` / `WordThrow` 클립과 Animator 상태를 추가했습니다.
재생은 `Animator.Play()`를 사용합니다. 발사 시점은 `WordThrow` 클립의 `ThrowEventTrigger` 이벤트로 조절합니다.
명중은 공격 시작부터 `ComboWindowOpenTrigger`까지 매 프레임 `LateUpdate`에서 판정합니다.
애니메이션, 조준 회전, 텍스트 크기 보정 후의 텍스트 크기와 회전에 맞춘 `Physics2D.OverlapBox`를 사용합니다.
`AttackEventTrigger`에서도 같은 판정을 수행하며, 한 타에 같은 대상은 한 번만 피해를 받습니다.
콤보 입력 구간이 열리는 복귀 동작에서는 판정을 중단하고, 다음 타를 시작하면 다시 감지합니다.
공격 종료·취소·단어 교체·비활성화 시 판정이 종료되고 일시 정지 중에는 검사하지 않습니다.
자체 시간·각도 기반 스윙은 사용하지 않습니다.
현재 무기를 휘둘러도 검기나 메쉬 잔상을 표시하지 않습니다.
`Player.prefab`의 `VfxModule`과 `TextWeapon.prefab`의 `WordSwingMeshTrail`을 비활성화했습니다.
메쉬 잔상을 다시 켜면 텍스트 끝의 이동 경로를 메쉬 리본으로 표시하고 공격이 끝나면 0.16초 동안 사라집니다.
`Word Swing Mesh Trail`의 `Color`, `Lifetime`, `Minimum Sample Distance`로 모양과 잔상을 조절합니다.
`Pixel Size`와 `Taper Steps`로 격자 간격과 계단형 꼬리 폭을 조절해 픽셀 트레일 느낌을 맞춥니다.
프리팹의 `WordSwingMeshTrail` 컴포넌트가 켜져 있어야 애니메이션 이벤트를 수신합니다.
`Trail Material`은 메쉬 정점 색상과 알파를 직접 출력하는 `WordTrail.mat`을 사용하며 비행 트레일에도 복사합니다.
트레일 시작·종료는 검 휘두르기 클립의 `TrailStartTrigger`와 `TrailEndTrigger` 애니메이션 이벤트로 조절합니다.
차징 휘두르기와 투척 동작에도 같은 트레일 이벤트를 사용합니다.
투척 동작의 트레일은 발사 직전에 종료하고 발사된 단어에 픽셀 메쉬 트레일을 생성합니다.
비행 트레일은 무기 트레일의 색·수명·픽셀 크기·테이퍼 설정을 복사하며, 벽이나 보스에 박히면 생성을 멈추고 사라집니다.

보스 명중 시 기존 히트 이펙트와 함께 `BossHitSquareBurst` 네모 파티클을 생성합니다.
각 보스의 `Boss > Hit Particles > Hit Particle Color`에서 파티클 색을 지정합니다.
`SpikeBoss`는 현재 흰색 스프라이트에 맞춰 흰색으로 지정했습니다.
근접 공격은 콜라이더 표면의 바깥쪽 노멀을 구하고, 투척은 충돌 판정의 노멀을 그대로 사용합니다.
`TextWeaponDamageModule > Boss Hit Particles`와 `EffectCreateManager > Effects`에
`BossHitSquareBurstPool`을 연결했으며, 투척 시에도 이 설정을 복사합니다.
개수·크기·속도·수명은 `BossHitSquareBurst.prefab`의 Particle System에서 조절합니다.

검증 메뉴: `Tools > KYM > Verify Text Weapon`.
한글 글리프, 임의 문자열 주입, 길이 제한, 중복·자기 피해 방지, 공격 취소,
일시 정지, 씬의 스크립트 연결을 검사하고 `Logs/TextWeaponVerification`에 결과와 미리보기를 저장합니다.
