# 텍스트 무기

기존 총·칼·망치·창·주먹 분류와 스프라이트 무기 교체 시스템을 제거했습니다.
주입받은 문자열 자체를 월드 공간에 표시하고 첫 글자의 끝을 손에 고정해 휘두릅니다.

- `TextWeaponModule`: 텍스트 표시, 길이 제한, 장착 및 휘두르기. Visual의 손 아래에 붙입니다.
- `TextWeaponDamageModule`: 표시된 텍스트의 회전된 사각형으로 피해를 판정합니다. 무기와 같은 오브젝트에 붙입니다.
- `VoiceWeaponCombatModule`: `VoiceWeapon.onStartSound`의 문자열을 그대로 주입합니다. 기존 라벨별 무기 매핑은 필요 없습니다.
- `PlayerInputReader`: New Input System의 마우스 왼쪽 버튼으로 공격을 요청합니다.

`TestScene`의 오른손에 `TextWeapon.prefab`을 연결했습니다. 초기 예시 단어는 `김용민`입니다.
`TextWeaponModule.SetText("김용민")` 또는 `VoiceWeaponCombatModule.InjectText("김용민")`으로
어떤 문자열이든 전달할 수 있습니다. `SetText`는 장착만 하며 `InjectText`는 기본적으로 장착 후 한 번 공격합니다.
Inspector의 `Attack On Injection`을 끄면 주입 후 클릭으로만 공격합니다.
주입된 단어는 음성이 끝나도 계속 장착되며 빈 문자열을 `SetText`로 전달하면 해제합니다.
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
새 애니메이션 클립은 추가하지 않습니다. 텍스트는 기존 Sword의 손·무기 회전 곡선을 따라갑니다.
명중은 공격 시작부터 `ComboWindowOpenTrigger`까지 매 프레임 `LateUpdate`에서 판정합니다.
애니메이션, 조준 회전, 텍스트 크기 보정 후의 텍스트 크기와 회전에 맞춘 `Physics2D.OverlapBox`를 사용합니다.
`AttackEventTrigger`에서도 같은 판정을 수행하며, 한 타에 같은 대상은 한 번만 피해를 받습니다.
콤보 입력 구간이 열리는 복귀 동작에서는 판정을 중단하고, 다음 타를 시작하면 다시 감지합니다.
공격 종료·취소·단어 교체·비활성화 시 판정이 종료되고 일시 정지 중에는 검사하지 않습니다.
자체 시간·각도 기반 스윙은 사용하지 않습니다.

검증 메뉴: `Tools > KYM > Verify Text Weapon`.
한글 글리프, 임의 문자열 주입, 길이 제한, 중복·자기 피해 방지, 공격 취소,
일시 정지, 씬의 스크립트 연결을 검사하고 `Logs/TextWeaponVerification`에 결과와 미리보기를 저장합니다.
