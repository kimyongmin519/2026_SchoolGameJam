# 검기 이펙트 연결

현재는 검기 제거 요청에 따라 `Player.prefab`의 `VfxModule`을 비활성화했습니다.
아래 내용은 다시 활성화할 때 사용하는 연결 설명입니다.

`TestScene`의 `Player/Visual/VFX`에 `VfxModule`, 그 자식 `SwingEffect`에 `SpriteRenderer`, `Animator`, `SpriteAnimationEffect`를 연결했습니다. 이펙트는 평소 비활성화되어 있으며, 생성·파괴하지 않고 같은 오브젝트를 재사용합니다.

1. 검기 스프라이트로 Animation Clip을 만듭니다. **SwingEffect 오브젝트를 선택한 상태에서** Animation 창에서 만들면 SpriteRenderer의 Sprite를 애니메이션할 수 있습니다. 클립의 **Loop Time을 해제**합니다.
2. `01.Graphics/Animations/Player/SwingEffect.controller`를 열고 `SwingEffect` 상태의 **Motion**에 만든 클립을 넣습니다. 다른 상태로 향하는 Transition은 필요 없습니다. 클립 끝의 종료 이벤트도 필요 없습니다.
3. 씬의 `Player/Visual/VFX/SwingEffect`에서 위치·회전·크기와 SpriteRenderer의 Sorting Layer/Order를 조절합니다. 위치는 Visual 기준이며, 기본 Sorting Order는 10입니다.
4. Play에서 공격하면 `SwordSwing.anim`의 0.13333334초 Animation Event가 `AgentTrigger.AttackEventTrigger()`를 호출합니다. 원하는 타이밍으로 이 이벤트를 옮길 수 있습니다.

아직 Motion이 비어 있으므로 검기 클립을 연결하기 전에는 이펙트가 표시되지 않고 설정 경고가 나옵니다.

호출 흐름은 `Animation Event → AgentTrigger.AttackEventTrigger() → OnAttackEvent → VfxModule.PlaySwingEffect() → SpriteAnimationEffect.TryPlay()`입니다. VfxModule은 ModuleOwner에서 AgentTrigger를 가져와 OnAttackEvent를 구독하고 비활성화 시 구독을 해제합니다. SpriteAnimationEffect는 Animator를 처음부터 재생하고 재생 완료 시 자기 오브젝트를 끕니다. 연속 요청은 같은 이펙트를 처음부터 재생합니다. Animator의 속도와 업데이트 모드를 따르며 별도의 고정 시간 타이머는 사용하지 않습니다.

다른 플레이어에 연결할 때도 VfxModule은 ModuleOwner 아래의 활성 자식에, SpriteAnimationEffect는 그 아래 별도 자식에 붙입니다. AgentTrigger는 공격 Animator와 같은 오브젝트에 있어야 합니다. VfxModule을 끄거나 플레이어를 비활성화하면 재생 중인 이펙트도 꺼집니다.

검증: `Tools > KYM > Verify Sprite Animation Effect`에서 첫 프레임, 재시작, Animator 속도, 종료 후 비활성화와 씬 연결을 검사할 수 있습니다.
