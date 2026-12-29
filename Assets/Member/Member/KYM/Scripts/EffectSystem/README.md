# 이펙트 생성 및 풀링

`EffectCreateEvent → GameEventChannelSO → EffectCreateManager → IEffect.Play → Completed → 풀 반환`

## 설정

1. `03.GameAssets/Prefabs/EffectCreateManager.prefab`을 씬에 배치합니다. `03.GameAssets/Channels/EffectChannel.asset`이 이미 연결되어 있습니다. 직접 컴포넌트를 붙여 `Effect Channel`에 `GameEventChannelSO` 에셋을 연결해도 됩니다. 같은 채널을 사용하는 매니저는 씬에 하나만 배치합니다.
2. 이펙트 프리팹 루트에 `SpriteEffect` 또는 `ParticleEffect`를 하나만 붙입니다. 다른 `IPoolable` 컴포넌트를 함께 붙이지 않습니다.
3. `SpriteEffect`는 같은 루트의 `SpriteRenderer`를 사용합니다. `Frames`와 프레임당 시간 `Frame Time`을 지정합니다. 애니메이션 클립은 필요하지 않습니다.
4. `ParticleEffect`는 루트와 자식의 `ParticleSystem`을 재생합니다. 모든 파티클의 `Looping`을 끕니다. 파티클 시간 설정은 각 ParticleSystem 설정을 따릅니다. 자동 풀 반환을 위해 런타임에 `Play On Awake`와 `Stop Action`은 비활성화합니다.
5. `Create > Lib > Pool > Item`으로 `PoolItemSO`를 만들고 `Prefab`과 미리 생성할 수량 `Init Count`를 설정합니다. 매니저의 `Effects` 목록에 등록합니다. 런타임 풀은 매니저가 직접 생성하므로 별도 `PoolInitializer`나 `PoolManagerSO` 에셋이 필요하지 않습니다.

## 호출

```csharp
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using UnityEngine;

// 호출 컴포넌트의 Inspector에서 할당
[SerializeField] private GameEventChannelSO _effectChannel;
[SerializeField] private PoolItemSO _hitEffect;

// 기본 위치 재생 (흰색, 회전 없음)
_effectChannel.RaiseEvent(new EffectCreateEvent(_hitEffect, transform.position));

// 방향과 색을 지정해 재생 (+X 기준)
float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
var data = new EffectPlayData(transform.position, Quaternion.Euler(0f, 0f, angle), Color.red);
_effectChannel.RaiseEvent(new EffectCreateEvent(_hitEffect, data));
```

흰색 요청은 파티클 프리팹의 원래 Start Color/그라데이션을 유지하고, 다른 색 요청은 Start Color를 덮어씁니다. 스프라이트는 요청한 색을 그대로 적용합니다. 스프라이트 시간은 `Time.deltaTime`을 사용합니다.

프레임 재생 완료 또는 모든 파티클 종료 시 `Completed`로 반환합니다. 동시 호출은 각각 별도 인스턴스를 빌리고, 미리 생성한 수량이 부족하면 기존 풀 라이브러리가 확장합니다. 매니저를 비활성화하거나 `StopAllEffects()`를 호출하면 재생 중인 이펙트를 중단하고 반환합니다. 풀에 들어 있는 동안은 재생하지 않으며, 이펙트를 직접 비활성화해도 반환합니다.

새 이펙트는 `PooledEffect`를 상속하여 `OnPlay`와 `OnStop`을 구현하고 재생 종료 시 `Stop()`을 호출하면 됩니다. 매니저는 `IEffect`만 참조하므로 새 타입에 대한 분기나 enum 추가가 필요하지 않습니다. 프리팹 파괴나 `Destroy` 방식의 종료 대신 `Stop()`을 사용합니다.

## Spike 보스 반사 파티클

`03.GameAssets/Effects/ReflectionSquareBurst.prefab`은 흰색 4×4 네모 텍스처를 사용하는 16개 입자의 단발 이펙트입니다. 로컬 +X 방향으로 튀며, 약 0.22~0.42초 동안 크기와 투명도가 줄어듭니다. Z 방향 속도는 0으로 유지합니다. 풀 에셋은 `ReflectionSquareBurstPool.asset`이며 8개를 미리 생성합니다.

매니저 프리팹에 풀 에셋을 등록했고 `TestScene`에 매니저를 배치했습니다. `BossReflectMover` 프리팹의 Effect Channel과 Reflection Effect를 연결하여 이를 포함하는 `SpikeBoss`에도 적용됩니다. 반사한 각 면의 `RaycastHit2D.point`에서 벽 normal 쪽으로 Skin만큼 띄워 생성하며, 로컬 +X를 해당 normal 방향으로 회전시킵니다. 모서리에서 두 면에 반사되면 각 면에 하나씩 재생합니다.
