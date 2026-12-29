# 스크린 피드백

기존 `FeedbackPlayer → AbstractFeedback` 흐름에 `ScreenFeedback`을 연결합니다.
`ScreenFeedback`은 같은 GameObject의 활성 `ScreenFeedbackEffect` 컴포넌트를 실행합니다.
현재 효과는 `CameraShakeFeedbackEffect`이며, 나중에 비네트 효과를 추가해도
`ScreenFeedback`이나 쉐이크 매니저를 수정할 필요가 없습니다.

## 설치

1. 씬에서 **FollowCam 등 CinemachineCamera가 있는 오브젝트**를 선택합니다.
2. `Tools > KYM > Screen Feedback > Setup Selected Cinemachine Camera`를 실행합니다.
   `CameraShakeManager`가 추가되고 기본 이벤트 채널이 연결됩니다. 씬 저장은 직접 합니다.
   Main Camera의 CinemachineBrain에 붙이는 컴포넌트가 아닙니다.
3. `03.GameAssets/ScreenFeedback/ScreenFeedbackManager.prefab`을 씬에 하나 배치합니다.
   `ScreenFeedbackManager`에 히트용 `ScreenFeedback`과 기본 이벤트 채널이 연결되어 있습니다.
4. 명중한 공격은 같은 이벤트 채널에 `HitScreenFeedbackRequestedEvent`를 전달합니다.
   매니저가 요청을 받고 자신이 가진 `ScreenFeedback.CreateFeedback()`을 직접 호출합니다.
   UnityEvent 등에서는 `ScreenFeedbackManager.PlayHitFeedback()`을 직접 호출할 수도 있습니다.

별도의 효과 묶음이 필요하면 기존 `ScreenFeedback.prefab`도 사용할 수 있습니다.
이 프리팹은 `FeedbackPlayer`, `ScreenFeedback`, `CameraShakeFeedbackEffect`를 포함합니다.

효과의 `_settings`에서 지속 시간(초), 위치 진폭(X/Y 월드 단위), 회전 진폭(Z축 각도),
노이즈 주파수, 비스케일 시간을 조절합니다. 진폭은 최대치이며 선형으로 감쇠합니다.
기본 설정은 0.2초, 위치 0.12, 회전 1도이며 히트 스톱 중에도 진행합니다.
매니저의 최대 합산 진폭으로 연속 피격 시 과도한 흔들림을 제한합니다.

## 실행과 중단

TestScene에는 FollowCam의 `CameraShakeManager`와 중앙 `ScreenFeedbackManager`가 연결되어 있습니다.
`TextWeaponDamageModule`이 유효한 대상에게 피해를 전달한 뒤 히트 피드백을 요청합니다.
TextWeapon 프리팹에는 요청 채널이 연결되어 있습니다.
적 프리팹에는 스크린 피드백 컴포넌트나 채널이 필요하지 않습니다.
처치 시에도 같은 명중 요청을 사용하며, 빈 공격·이미 죽은 대상은 요청하지 않습니다.
쉐이크 강도는 `ScreenFeedbackManager` 오브젝트의 `CameraShakeFeedbackEffect`에서 조절합니다.
같은 히트 피드백을 연속 요청하면 하나의 효과를 재시작합니다.

- 같은 효과 컴포넌트에서 다시 실행하면 해당 쉐이크의 시간이 재시작됩니다.
- 서로 다른 효과 컴포넌트의 쉐이크는 합산됩니다.
- `StopAllFeedbacks()` 또는 `StopFeedback()`은 해당 오브젝트의 효과만 중단합니다.
- 피드백/효과 비활성화, 풀 반환 시 해당 쉐이크를 중단합니다.
- `ScreenFeedbackManager` 비활성화 시 요청 구독을 해제하고 자신의 히트 피드백을 중단합니다.
- `CameraShakeManager` 비활성화 시 구독을 해제하고 모든 쉐이크를 제거합니다.
- 직접 호출할 때는 `manager.Shake(source, settings)`, `manager.StopShake(source)`를 사용합니다.
  `source`는 효과 수명을 대표하는 UnityEngine.Object이며 null은 허용하지 않습니다.
- 이벤트로 호출할 때는 동일한 `GameEventChannelSO`에
  `CameraShakeRequestedEvent(source, settings)` / `CameraShakeStoppedEvent(source)`를 전달합니다.

카메라별로 다른 이벤트 채널을 지정하면 분할 화면에도 사용할 수 있습니다.
Cinemachine 상태의 Noise 단계에서 위치/회전 보정만 적용하므로 추적 Transform을 덮어쓰거나
원점 복원으로 카메라 추적을 방해하지 않습니다. 카메라 전환 시에는 채널을 공유하는
각 CinemachineCamera에 매니저를 설정합니다.

## 보스와 플레이어 사이 카메라 추적

TestScene의 `FollowCam`에는 `BossPlayerCameraFollow`가 연결되어 있습니다.
플레이어와 보스의 중간 지점 방향을 5% 반영하고 `SmoothDamp`로 부드럽게 따라갑니다.
추적 기준은 컴포넌트 활성화 당시의 카메라 위치이며, Transform 자체에는 이동을 누적하지 않습니다.
편집 중에는 추적을 적용하지 않습니다.

- `_followStrength`: 중간 지점의 반영 비율. 기본값 `0.05`.
- `_smoothTime`: 추적 완충 시간. 기본값 `0.35`초.
- `_maxOffset`: 원래 구도에서 이동할 수 있는 X/Y 최대 거리. 각각 `0.25`.
- `_player`, `_boss`: 씬에 배치된 두 캐릭터의 Transform.

피격 쉐이크가 적용된 뒤 최종 위치를 제한하므로 합산 이동도 X/Y 각각 ±0.25를 넘지 않습니다.
대상이 없거나 비활성화되면 원래 구도로 부드럽게 복귀하며, 일시 정지 중에는 추적 이동을 멈춥니다.

## 비네트 확장

### 플레이어 피격 / 차징 반사

`ScreenFeedbackManager.prefab`에는 `PPManager`와 `HitStopManager`가 연결되어 있습니다.
기존 TestScene 인스턴스에도 프리팹을 통해 적용됩니다.

- 플레이어의 실제 `Health.OnDamaged` → `PlayerDamagedScreenFeedbackRequestedEvent`
  → 빨간 픽셀 비네트(기본 0.35초, 강도 0.7)와 ScreenFeedbackManager의 Player Damage Shake를 함께 재생한다.
- 차징 공격의 투사체 반사 성공 → `ProjectileReflectedScreenFeedbackRequestedEvent`
  → 초록 픽셀 비네트(기본 0.28초, 강도 0.65)와 전체 게임 히트 스톱(기본 0.08초).
- 일반 공격 명중은 기존 쉐이크만 재생합니다. 무적 중 거부된 피해는 빨간 비네트를 재생하지 않습니다.
- 반사는 겹친 투사체를 모두 처리한 뒤 공격당 한 번 히트 스톱을 요청합니다.

PPManager의 색상, 지속 시간, 강도, `Vertical Pixels`(작을수록 픽셀이 큼),
`Inner Radius`, `Softness`로 모양을 조절합니다. 화면 비율에 맞춰 사각 픽셀 크기를 유지합니다.
기본 Vertical Pixels는 48이며, 직선 테두리와 잘린 모서리를 픽셀 계단으로 표현합니다. 비네트 마스크의 불투명도는 5단계 간격으로 나누고 시간에 따른 소멸은 기존처럼 부드럽게 유지합니다.
Canvas 오버레이에 전용 셰이더로 마스크를 그리므로 기존 URP Volume 프로필을 변경하지 않습니다.
입력을 가로채지 않으며 기본 정렬 순서는 100입니다. HUD와의 앞뒤 관계는 `Sorting Order`로 조절합니다.
셰이더를 직접 참조하므로 빌드에서 셰이더 검색/포함 설정은 필요하지 않습니다.

연속 요청은 하나의 비네트를 해당 색상으로 재시작하며, 비네트와 히트 스톱 모두 비스케일 시간으로
만료됩니다. HitStopManager는 정지 전 시간 배율로 복원하며 비활성화 시에도 복원합니다.
이미 일시 정지 중이면 새로운 히트 스톱을 시작하지 않습니다.
다른 씬에서도 Player와 두 매니저에 동일한 이벤트 채널을 연결해야 합니다.

### Inspector 조절 위치

`03.GameAssets/ScreenFeedback/ScreenFeedbackManager.prefab` 또는 씬의 해당 인스턴스에서:

- **PPManager → Player damage**: 피격 비네트 Color / Duration / Intensity.
- **ScreenFeedbackManager → Player Damage Shake**: 피격 카메라 흔들림. 기본 Duration 0.25초, Position Amplitude X/Y 0.2, Rotation Amplitude 1.2도, Frequency 28.
- **PPManager → Charged projectile reflection**: 차징 투사체 반사 비네트 Color / Duration / Intensity.
- **HitStopManager → Reflection Duration**: 반사 시 게임 정지 시간.
- **CameraShakeFeedbackEffect → Settings**: 플레이어 공격이 적에게 명중할 때의 기존 카메라 흔들림.

카메라 오브젝트의 **CameraShakeManager → Max Position Offset / Max Rotation Offset**은 합산 흔들림 상한이다. BossPlayerCameraFollow의 Max Offset도 최종 카메라 이동 폭을 제한한다.

차징 공격 트레일은 `03.GameAssets/Prefabs/TextWeapon.prefab`의 **WordSwingMeshTrail → Charged Color**에서 지정한다. 기본은 진한 파랑 `(0.05, 0.2, 0.85, 0.7)`이며, Color는 일반 공격·투척 트레일 색상이다. 각 공격 시작 시 색상을 저장해 종료 후 잔상이 사라지는 동안에도 해당 색상을 유지한다.

### 공용 ScreenFeedback 효과 추가

`ScreenFeedbackEffect`를 상속한 `VignetteFeedbackEffect`를 만들고 `PlayEffect()`에서
별도의 이벤트 채널 요청을 PP 매니저로 전달합니다. `StopEffect()`에서는 자신의 요청만 취소합니다.
이를 `ScreenFeedback`과 같은 오브젝트에 붙이면 쉐이크와 함께 실행됩니다.
효과는 `AbstractFeedback`을 별도로 상속하지 않습니다. 그래야 `FeedbackPlayer`가 중복 실행하지 않습니다.

## 검증

`Tools > KYM > Verify Screen Feedback`은 임시 씬에서 이벤트 전달, 재실행,
중첩/개별 중단, 시간 스케일, 감쇠/만료, 진폭 제한, Cinemachine 상태 보정,
비활성화 구독 해제 및 프리팹 연결을 확인합니다. 적 컴포넌트가 없는 피해 대상에 대한
실제 텍스트 무기 명중, 처치, 중복 명중 차단 및 빈 공격도 검사합니다.
