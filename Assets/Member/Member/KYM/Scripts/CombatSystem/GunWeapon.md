# 총 무기

`03.GameAssets/Prefabs/GunExample.prefab`은 전용 `GunWeapon`, `WeaponExample.prefab`과 `FistWeapon.prefab`은 변신용 `MeleeWeapon`을 사용합니다. 모두 자식 `GunAttack`의 `GunAttackModule`과 자식 `firePoint`를 사용합니다. Gun 데이터로 바꾸면 기존 변신 무기도 총을 발사하고, 근접 데이터로 바꾸면 다시 기존 오버랩 공격을 사용합니다. `GameObject > KYM > Gun Weapon` 메뉴로 전용 예제를 생성할 수 있습니다.

## 애니메이션과 총구 설정

1. 무기를 플레이어의 Visual/손 아래에 놓습니다. `firePoint`를 총구 위치로 이동합니다. 발사 위치는 이벤트가 발생하는 순간의 `firePoint.position`입니다.
2. Animator의 `Base Layer.GunFire` 상태에 직접 만든 발사 클립을 연결합니다. 현재는 Motion이 비어 있는 상태만 준비되어 있습니다. 새 애니메이션 클립은 만들지 않았습니다. 클립이 없으면 가시적인 모션 없이 한 발을 즉시 처리합니다.
3. 원하는 발사 프레임에 `AttackEventTrigger` Animation Event를 넣습니다. Animator와 같은 Visual 오브젝트의 `AgentTrigger`가 이벤트를 받습니다. 이벤트가 여러 번 호출돼도 한 공격에 한 발입니다.
4. 타격 이벤트가 없는 클립은 `Gun.asset > Attack Hit Normalized Time`(기본 0.4)에 발사합니다. Animator 속도와 일시정지를 따르며 별도의 시간 타이머는 사용하지 않습니다.
5. 마지막 프레임의 `AnimationEndTrigger` 또는 애니메이션 한 사이클 완료로 공격 잠금이 풀립니다. 공격 중 추가 요청은 예약하지 않습니다. 발사 전 취소/무기 교체/비활성화는 대기 발사를 취소합니다.

발사 방향은 `PlayerRenderer.FacingDirection`입니다. 현재 기본 Visual +Y와 Angle Offset 설정을 반영하며, 반동 애니메이션에 의해 손이나 총구의 회전이 변해도 플레이어가 바라보는 방향으로 발사합니다. 발사된 총알은 무기의 자식이 아니며, 이후 조준 방향이나 무기 교체를 따라 꺾이지 않습니다.

## 무기 데이터와 음성

`03.GameAssets/Weapons/Gun.asset`은 `Attack Type = Projectile`이며 기존 Pistol 스프라이트를 참조합니다. `Combo Attacks`의 첫 AnimParamSO(`GunFire`)를 발사 애니메이션으로 사용합니다. 다른 상태를 쓰려면 이 AnimParamSO의 Param Name을 변경하세요. `Bullet Prefab`, `Bullet Speed`, `Bullet Lifetime`, `Attack Damage`, `Knockback Force`, `Damage Layers`, `Hit Triggers`를 이 데이터에서 조절합니다. 기존 근접 무기 데이터의 Attack Type 기본값은 Melee입니다.

TestScene의 음성 바인딩 `총`은 Gun 데이터로 연결되어 있습니다. 기존 VoiceWeapon 인식 이벤트가 무기를 교체하고 준비된 시점에 한 번 공격합니다. 클릭/E키 바인딩은 추가하지 않았습니다. 코드에서는 다른 무기와 동일하게 `weapon.ChangeWeapon(gunData)`와 `weapon.TryAttack()`을 호출할 수 있습니다.

총알은 발사 시 데이터 값을 복사하여 무기 교체나 SO 변경 후에도 기존 피해량/속도/수명을 유지합니다. 자신의 플레이어 계층은 무시하고 CircleCollider2D Cast로 이동 경로의 가장 가까운 유효 충돌을 검사합니다. Hit Layers에는 Gun 데이터의 Damage Layers를 사용하며, 해당 레이어의 벽 등 비피해 오브젝트에 충돌해도 소멸합니다. 기본값은 Enemy 레이어(6)입니다. 충돌 시 팀의 `GDH.IDamagable`로 피해를 한 번 주고 소멸하며, 미충돌 총알도 수명이 끝나면 소멸합니다.

기본 Bullet 프리팹은 노란 선 모양의 간단한 LineRenderer를 사용합니다. 외형을 바꿀 때는 이 렌더러와 Bullet의 Visual Line 참조를 제거하고 SpriteRenderer 등으로 교체할 수 있습니다. 현재 총알은 발사 시 Instantiate, 충돌/수명 종료 시 Destroy하며 별도의 풀은 사용하지 않습니다.

`Tools > KYM > Verify Gun Weapon`은 임시 씬에서 발사 이벤트/이벤트 없는 재생 비율/일시정지/총구 위치/방향/중복 방지/취소/충돌 피해/수명/음성 연결을 검증합니다. 검증용으로 기존 공격 클립을 메모리에서만 복제하며 원본 클립이나 사용자 씬을 저장하지 않습니다. 결과는 `Temp/GunWeaponVerification/result.txt`입니다.
