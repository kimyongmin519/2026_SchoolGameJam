# BGM Manager

`03.GameAssets/Prefabs/BgmManager.prefab`을 씬에 하나 배치한다. 기존 `PCM/InGameSound.mixer`의 BGM 그룹과 전용 BGMChannel을 연결해 두었다. Initial Clip에는 `SoundClipSO`를 지정하면 시작 시 재생하고, 비워두면 요청을 기다린다.

```csharp
using KYM.AudioSystem;

bgmManager.PlayBGM(phaseOneSound, 0f);   // 즉시 재생
bgmManager.PlayBGM(phaseTwoSound, 1.5f); // 1.5초 크로스페이드
bgmManager.StopBGM(1f);               // 1초 페이드아웃
bgmManager.SetVolume(0.5f);
```

- Blend Duration을 생략하거나 음수로 전달하면 Default Blend Duration(기본 1.5초)을 사용한다. 0이면 즉시 교체한다.
- Blend Curve로 전환 이징을 조절한다. 기존 곡은 현재 볼륨에서 0으로, 새 곡은 0에서 목표 볼륨으로 함께 전환한다. 같은 곡 요청은 재생 위치를 초기화하지 않는다.
- 전환 중 다른 곡을 요청하면 현재 음량에서 다음 전환을 시작한다. 이미 재생 중인 곡으로 돌아가도 그 재생 위치를 유지한다. 중첩 전환에 필요한 AudioSource를 생성하고, 끝난 소스는 정지·비운 뒤 재사용한다.
- SoundClipSO의 loop, volume, pitch 값이 재생 소스에 적용된다. 실제 소스 볼륨은 전환 게인 × SoundClipSO volume × 매니저 Volume이다.
- PauseBGM()은 재생과 전환 진행을 함께 멈추고 ResumeBGM()은 이어서 진행한다. 일시정지 중 StopBGM()을 요청하면 즉시 정리한다.
- Use Unscaled Time은 기본 true로 게임의 Time.timeScale이 0이어도 전환을 진행한다. PauseBGM()으로 명시적으로 멈추면 전환도 멈춘다.
- 비활성화 시 모든 BGM과 채널 구독을 정리한다. CurrentClip은 현재 선택한 SoundClipSO이며 TrackChanged(SoundClipSO)으로 변경을 구독할 수 있다.

이벤트로도 요청할 수 있다. 보내는 쪽과 매니저에 같은 `BGMChannel.asset`을 지정한다.

```csharp
bgmChannel.RaiseEvent(new PlayBGMEvent(phaseTwoSound, 1.5f));
bgmChannel.RaiseEvent(new StopBGMEvent(1f));
```

보스 2페이즈 곡은 `SpikeBoss` 프리팹의 `Phases` 오브젝트에 붙은 `BossPhaseModule`에서 `_phaseTwoBgm`에 `Spike_Phase2` SoundClipSO를 넣는다. `_bgmChannel`에는 BgmManager와 동일한 BGMChannel을 연결한다. 체력이 설정 비율 이하가 되어 페이즈가 바뀌면 지정한 곡을 크로스페이드로 재생한다. 1페이즈 곡은 씬의 BgmManager 인스턴스에서 Initial Clip에 `Spike_Phase1`을 지정한다.
