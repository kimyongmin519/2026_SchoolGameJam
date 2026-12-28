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
3. `03.GameAssets/ScreenFeedback/ScreenFeedback.prefab`을 씬에 배치합니다.
   `FeedbackPlayer`, `ScreenFeedback`, `CameraShakeFeedbackEffect`와 기본 채널이 연결되어 있습니다.
4. 피격, 공격, 폭발 등의 기존 이벤트에서 이 프리팹의
   `FeedbackPlayer.PlayAllFeedbacks()` 또는 `ScreenFeedback.CreateFeedback()`을 호출합니다.
   각 상황에 맞게 프리팹을 복제하거나 기존 피드백 오브젝트에 두 컴포넌트를 추가해도 됩니다.
   기존 적의 hitFeedback/deathFeedback에도 이 프리팹의 FeedbackPlayer를 지정할 수 있습니다.

효과의 `_settings`에서 지속 시간(초), 위치 진폭(X/Y 월드 단위), 회전 진폭(Z축 각도),
노이즈 주파수, 비스케일 시간을 조절합니다. 진폭은 최대치이며 선형으로 감쇠합니다.
기본 설정은 0.2초, 위치 0.12, 회전 1도이며 히트 스톱 중에도 진행합니다.
매니저의 최대 합산 진폭으로 연속 피격 시 과도한 흔들림을 제한합니다.

## 실행과 중단

- 같은 효과 컴포넌트에서 다시 실행하면 해당 쉐이크의 시간이 재시작됩니다.
- 서로 다른 효과 컴포넌트의 쉐이크는 합산됩니다.
- `StopAllFeedbacks()` 또는 `StopFeedback()`은 해당 오브젝트의 효과만 중단합니다.
- 피드백/효과 비활성화, 풀 반환 시 해당 쉐이크를 중단합니다.
- 매니저 비활성화 시 구독을 해제하고 모든 쉐이크를 제거합니다.
- 직접 호출할 때는 `manager.Shake(source, settings)`, `manager.StopShake(source)`를 사용합니다.
  `source`는 효과 수명을 대표하는 UnityEngine.Object이며 null은 허용하지 않습니다.
- 이벤트로 호출할 때는 동일한 `GameEventChannelSO`에
  `CameraShakeRequestedEvent(source, settings)` / `CameraShakeStoppedEvent(source)`를 전달합니다.

카메라별로 다른 이벤트 채널을 지정하면 분할 화면에도 사용할 수 있습니다.
Cinemachine 상태의 Noise 단계에서 위치/회전 보정만 적용하므로 추적 Transform을 덮어쓰거나
원점 복원으로 카메라 추적을 방해하지 않습니다. 카메라 전환 시에는 채널을 공유하는
각 CinemachineCamera에 매니저를 설정합니다.

## 비네트 확장

`ScreenFeedbackEffect`를 상속한 `VignetteFeedbackEffect`를 만들고 `PlayEffect()`에서
별도의 이벤트 채널 요청을 PP 매니저로 전달합니다. `StopEffect()`에서는 자신의 요청만 취소합니다.
이를 `ScreenFeedback`과 같은 오브젝트에 붙이면 쉐이크와 함께 실행됩니다.
효과는 `AbstractFeedback`을 별도로 상속하지 않습니다. 그래야 `FeedbackPlayer`가 중복 실행하지 않습니다.

## 검증

`Tools > KYM > Verify Screen Feedback`은 임시 프리뷰 씬에서 이벤트 전달, 재실행,
중첩/개별 중단, 시간 스케일, 감쇠/만료, 진폭 제한, Cinemachine 상태 보정,
비활성화 구독 해제 및 프리팹 연결을 확인합니다.
