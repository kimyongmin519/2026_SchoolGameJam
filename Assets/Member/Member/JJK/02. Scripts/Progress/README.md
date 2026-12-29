# 씬 진행 흐름

`Title → Progress Scene → WordChoice Scene → SpikeBoss Scene → Progress Scene → WordChoice Scene → NerdBoss Scene → Progress Scene`

- 모든 전환은 `JJK.SceneLoad.SceneLoader.Load(scenePath)`를 사용한다. 씬 이름이 겹치는 Title도 경로로 구분한다.
- Title의 Start는 `StageProgress.ResetProgress()`와 단어 인벤토리 초기화 후 Progress로 이동한다. 이번 플레이의 기록만 유지하며 디스크에 저장하지 않는다.
- `StageProgress.ClearedBossScenes`에 클리어한 보스 씬 경로를 보관한다. 현재 차례의 보스만 한 번 기록한다.
- `ProgressMap`은 기존 노드·선·핀 연출을 재생하고 `PresentationFinished`를 알린다. `ProgressSceneFlow`가 이를 받아 다음 단어 선택 씬으로 자동 이동한다.
- 현재 1·2번 노드만 SpikeBoss, NerdBoss에 대응한다. 나머지 세 노드는 잠겨 있다. 두 보스를 모두 클리어하면 Progress에서 완료 문구를 표시하며 머무른다.
- 단어 획득은 WordBoard의 기존 `WordInventoryReceiver.AcquireSelectedWord` 연결을 사용한다. `WordChoiceSceneFlow`는 벽 연출까지 끝난 뒤 현재 노드의 보스 씬으로 이동한다. 시간 초과 시 새 판을 보여 준다.
- 각 보스 씬의 `Level`에 있는 `BossBattleFlow`가 실제 보스의 `Health.OnDeath`를 구독해 기록하고, `BossClearUI.PresentationFinished` 이후 Progress로 돌아간다. UI 미리보기만으로는 진행도가 바뀌지 않는다.
- 두 보스 씬의 루트에 JJK의 `BossIntro` 프리팹 인스턴스를 직접 배치했다. 이름과 초상은 해당 인스턴스의 Text·Image에 설정한다. `Level > BossBattleIntroFlow`는 씬의 BossIntro를 참조하며 입장 시 입력·플레이어 이동·보스 AI·물리를 잠근다. 씬 전환이 열린 뒤 인트로를 재생하고, Canvas가 숨겨진 뒤 `BossIntro.Finished` 신호에서 전투를 시작한다. 재생 후에도 씬 오브젝트를 유지하며 Canvas만 숨긴다. 원래 비활성화돼 있던 컴포넌트와 물리는 그대로 유지한다.
- 보스 사이에는 단어를 유지한다. 마지막 보스 클리어, 플레이어 사망, Title에서 새로 시작할 때 단어를 비운다. 사망 후 재도전은 WordChoice부터 시작한다.
- 보스를 추가할 때는 `StageProgress.BossScenes`에 씬 경로를 순서대로 추가하고, 해당 씬의 `Level`에 `BossBattleFlow`를 붙인 뒤 Build Profiles 씬 목록에도 등록한다.
