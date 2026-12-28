# 공용 Projectile

`KYM.CombatSystem.Projectile`은 보스, 일반 적, 플레이어, 함정에서 사용할 수 있는 직선 투사체다. 기존 BossSpikeProjectile의 스크립트 GUID와 직렬화 필드를 유지하므로 기존 스파이크 프리팹 연결과 설정을 그대로 사용한다.

프리팹 루트에 Projectile과 Rigidbody2D를 붙이고, 루트 또는 자식에 Collider2D를 붙인다. 원·박스·캡슐 등 Collider2D를 사용할 수 있다. 자식 콜라이더에는 별도 Rigidbody2D를 붙이지 않는다. 연결된 콜라이더는 초기화 때 트리거로 설정된다. 외형은 SpriteRenderer 등으로 자유롭게 구성한다.

```csharp
using KYM.CombatSystem;

Projectile shot = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
shot.gameObject.SetActive(true);
shot.Launch(transform, aimDirection);
```

Launch의 첫 인자는 발사자 루트 Transform이다. 보스나 Agent 상속은 필요하지 않으며 발사자의 자식 콜라이더를 무시한다. 발사자가 없는 함정 등은 null을 전달해도 된다. 방향은 자동 정규화하며 0이면 오른쪽을 사용한다. 외형의 기본 전방은 로컬 +X다.

- Speed, Damage, Knockback, Lifetime은 각 프리팹에서 설정한다.
- Damage Layers는 맞힐 대상, Wall Layers는 막히는 벽 레이어로 설정한다. 벽 레이어에 해당하면 피해보다 차단을 우선한다.
- 다른 Projectile은 무시하고, 이동 경로에서 가장 가까운 벽 또는 살아 있는 IDamagable 대상에 한 번 반응한 뒤 소멸한다.
- 발사자 비활성화·사망과 독립적으로 비행하며, 자기 수명이 끝나면 소멸한다.
- BossSpikeBurstSkill은 이 공용 컴포넌트의 12방향 생성만 담당한다.

`Tools/KYM/Verify Reflect Spike Boss`에서 기존 보스 패턴과 함께 일반 GameObject 발사자, 자식 BoxCollider2D, 발사자 피격 제외, 발사자 없는 투사체를 검증한다.
