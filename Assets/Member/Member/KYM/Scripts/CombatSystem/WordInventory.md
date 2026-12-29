# 문자열 인벤토리 연결

- `GDH New Test Scene`의 `BoardView > WordBoard > Word Selected`에 같은 오브젝트의 `WordInventoryReceiver.AcquireSelectedWord(string, float)`를 Dynamic으로 연결했다.
- 선택한 문자열은 `WordWeaponSession.Inventory`에 획득 순서대로 추가되고, 마지막에 얻은 문자열을 장착한다. 같은 문자열도 기존처럼 별도 항목으로 추가한다. 빙고판에서 얻은 단어는 선택 점수를 함께 저장하고, 장착 시 점수를 기본 공격 피해로 사용한다. 던진 단어를 회수해도 점수는 유지된다.
- `TextWeaponModule.Words`로 소지 목록을 읽고 `InventoryChanged`로 변경 알림을 받는다. 무기 모듈은 씬을 다시 만들 때도 같은 세션 인벤토리를 사용한다. 빈 문자열 입력은 무시한다.
- 단어를 던지면 남아 있는 첫 번째 단어를 자동 장착한다. 보유 단어가 하나라도 있으면 `WordIdle` 파라미터로 기존 `SwordIdle` 자세를 사용하고, 모두 던져 보유 목록이 비었을 때만 주먹 자세로 돌아간다. 회수 시 단어와 피해 점수를 복원하고 다시 단어를 드는 자세로 전환한다.
- 실행 시작 시 인벤토리는 비어 있다. 씬 이동이나 플레이어 오브젝트의 비활성화/파괴는 인벤토리를 초기화하지 않는다. 디스크에 저장하지 않으므로 게임을 종료하면 사라진다.
- 보스씬을 바로 테스트할 때는 무기 오브젝트의 `TextWeaponModule > Test Weapon > Grant Test Word`를 켜고 `Test Word`를 입력한다. 기본값은 꺼져 있다. 켜진 무기가 처음 초기화될 때 인벤토리가 비어 있으면 한 번 지급한다. 수집한 단어가 있으면 지급하지 않으며, 씬 이동이나 게임 오버/클리어 뒤에는 다시 지급하지 않는다. Play를 새로 시작하면 다시 테스트할 수 있다.
- `PlayerController`는 `Health.OnDeath`에서 자동으로 `WordWeaponSession.GameOver()`를 호출한다.
- 전체 게임 클리어 처리에서 `KYM.CombatSystem.WordWeaponSession.GameClear()`를 호출한다. Inspector UnityEvent로 연결할 때는 해당 씬의 오브젝트에 `WordInventoryReceiver`를 붙이고 `GameClear()`를 지정한다. 개별 보스 처치에는 연결하지 않는다.
- 게임 오버/클리어 전 던진 문자열은 초기화 후 회수할 수 없다. 에디터에서 Domain Reload를 끈 경우에도 새 Play 시작 시 초기화한다.
