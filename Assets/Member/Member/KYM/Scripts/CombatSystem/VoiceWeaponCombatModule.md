# 음성 무기 공격

팀원의 `VoiceWeapon`이 인식한 모델 라벨을 `onStartSound`로 전달하면 `VoiceWeaponCombatModule`이 무기를 교체하고, 변환 후반부터 기본 공격을 한 번 실행합니다. 음성 인식기나 마이크를 새로 만들지 않고 기존 `VoiceManager`를 사용합니다.

현재 `TestScene`의 `Player/Combat`에 연결되어 있습니다. Inspector의 `Bindings`에서 라벨과 WeaponDataSO를 변경할 수 있습니다.

| 모델 라벨 | 무기 데이터 | 공격 상태 |
| --- | --- | --- |
| 칼 | Sword | SwordSwing → SwordSwing2 |
| 망치 | Hammer | HammerSlam |
| 창 | Spear | SpearStab |
| 퍽 / 주먹 | Fist | RightPunch |

현재 음성 모델은 주먹 소리를 `주먹` 라벨로 반환합니다. `퍽`도 같은 Fist 데이터로 연결해 두었습니다. 한 번 감지할 때마다 MeleeWeapon 공격 한 번을 요청하며, 연속 펀치 러쉬는 실행하지 않습니다. 클릭/E키 공격 입력은 제거된 상태입니다.

주먹은 `Fist.asset > Combo Attacks > FistAttack`으로 기존 `Base Layer.RightPunch` 상태를 재생합니다. 애니메이션 클립과 Controller는 수정하지 않았습니다. 직접 만든 클립을 이 상태에 연결하거나 FistAttack의 Param Name을 원하는 상태 경로로 바꾸면 됩니다. 애니메이션 타격 프레임에 `AgentTrigger.AttackEventTrigger` 이벤트를 넣으면 그 순간 오버랩으로 피해를 줍니다. 이벤트가 없으면 Fist 데이터의 `Attack Hit Normalized Time`(현재 0.4)에 한 번 판정합니다. Damage Layers, Overlap Shape/Offset/Size와 Attack Damage도 Fist 데이터에서 조정합니다. 한 공격에서 같은 대상의 여러 콜라이더가 겹쳐도 피해는 한 번입니다.

무기 변환을 기다리는 최초 공격 요청만 보관합니다. 같은 무기를 공격하는 중의 감지와 중복 변환 요청은 추가 공격으로 예약하지 않습니다. 공격 종료 후 MeleeWeapon의 `Combo Reset Delay`(기본 0.6초) 안에 새 감지 이벤트가 들어오면 다음 콤보, 시간이 지나면 1타입니다. 이미 장착한 무기는 교체 연출 없이 공격합니다.

다른 무기를 감지하면 이전 종류의 대기 공격을 취소하고 마지막으로 감지한 종류로 교체합니다. Weapon의 `Attack Ready Progress`(기본 0.7)에 도달하면 새 무기의 애니메이션과 피해 범위로 공격하면서 남은 조각 조립을 진행합니다. 0은 변환 시작, 1은 변환 완료 후 공격입니다. 수동 교체가 음성 요청을 덮어쓰면 오래된 공격 요청은 취소합니다. `onEndSound`는 장착 해제나 공격 취소에 사용하지 않습니다. 일시정지 중의 새 감지와 매핑되지 않은 라벨은 무시합니다. 키보드·마우스 입력 연결은 PlayerController의 현재 설정을 따릅니다.

모듈은 IModule 초기화에서 플레이어의 Weapon과 PlayerRenderer를 찾고, 활성화/비활성화 시 이벤트를 구독/해제합니다. 다른 씬에 추가할 때는 플레이어의 Combat 오브젝트에 붙이고 기존 VoiceWeapon을 `Voice Source`에 연결하세요. 시작 시 매핑된 무기 조각을 Prewarm합니다. 현재 매핑은 기본 근접 공격을 지원하는 무기용입니다.

처리 경로는 `VoiceWeapon.onStartSound → Weapon.ChangeWeapon → 공격 가능 진행률 확인 → MeleeWeapon.TryAttack → Animator.Play → OverlapDamageCaster → GDH.IDamagable.TakeDamage`입니다. `CurrentWeapon`은 조립 완료 시 바뀌고, `AttackWeapon`은 공격 가능한 새 무기를 먼저 반환합니다. 무기별 애니메이션, 타격 시점, 피해량과 범위는 기존 무기 데이터를 사용합니다. 팀원의 VoiceWeapon, HUD, HealthModule 코드는 수정하지 않았습니다. TestScene에서 바인딩이 비어 있는 표시 전용 VoiceWeaponDisplay만 비활성화했습니다.

`Tools > KYM > Verify Voice Weapon Combat`는 별도 임시 씬에서 실제 음성 이벤트, 무기 교체, 콤보, Animator 상태와 팀 HealthModule의 체력 감소를 검사합니다. 검증 중 마이크는 시작하지 않으므로 실제 발음 인식 정확도는 Play에서 별도로 확인해야 합니다. 결과는 `Temp/VoiceWeaponVerification/result.txt`에 기록됩니다.
