# 픽셀 바깥 아웃라인

## 적용

1. 플레이어, 보스, 소품 등의 **SpriteRenderer가 있는 오브젝트**에 `SpritePixelOutline` 컴포넌트를 추가합니다.
2. 컴포넌트의 **Outline Material**에 이 폴더의 `SpritePixelOutline.mat`을 넣습니다. 원본 SpriteRenderer의 Material 슬롯은 그대로 둡니다.
3. 컴포넌트의 **Outline Color**, **Outline Width**를 조절합니다. 두께는 화면 픽셀이 아닌 원본 이미지 픽셀 기준 정수 0~8입니다. 0은 끄기입니다.

머티리얼은 여러 오브젝트에서 공유해도 됩니다. 실제 색상과 두께는 각 컴포넌트에서 설정하며 MaterialPropertyBlock으로 전달됩니다. 머티리얼만 원본 SpriteRenderer에 넣으면 테두리만 렌더링되므로 반드시 컴포넌트와 함께 사용합니다.

## 동작

- URP 2D 및 Universal Forward용 Unlit 외곽선입니다. 원본 스프라이트의 조명/피격 셰이더는 유지됩니다. 테두리는 2D Light의 영향을 받지 않습니다.
- 원본 알파를 사각형 커널로 확장합니다. 대각선 모서리를 포함한 픽셀 테두리이며 투명한 내부 구멍에도 테두리가 생깁니다.
- 독립된 확장 쿼드로 그리므로 이미지 끝까지 픽셀이 있어도 잘리지 않습니다. Sprite의 Full Rect/Tight 메시, 임의 피벗을 지원합니다.
- Animator의 Sprite 교체, flipX/flipY, Transform, Sorting Layer/Order, 원본 Color 알파, Renderer 비활성화를 따라갑니다. 에디터에서도 미리 표시됩니다.
- 생성한 메시/자식 오브젝트는 씬에 저장하지 않으며 컴포넌트를 끄거나 제거하면 정리됩니다. 기존 프리팹과 씬은 자동 변경하지 않습니다.
- 코드에서는 `Width`와 `OutlineColorValue`를 변경할 수 있습니다.

## 적용 범위와 비용

- SpriteRenderer의 **Draw Mode = Simple** 대상입니다. Sliced/Tiled에서는 외곽선을 숨깁니다.
- 일반 스프라이트 시트와 사각형으로 패킹한 Atlas를 지원하며, Atlas 회전도 UV에서 계산합니다. **Sprite Atlas의 Tight Packing은 꺼 주세요.** 불규칙하게 맞물린 Atlas 영역은 다른 스프라이트 픽셀이 테두리에 섞일 수 있습니다. Sprite Importer의 Mesh Type = Tight와는 별개의 설정입니다.
- SpriteMask, SpriteSkin 변형, 셰이더에서만 바꾸는 원본 알파/디졸브는 따라가지 않습니다. 스프라이트의 텍스처 알파를 기준으로 계산합니다.
- 오브젝트당 추가 드로우가 필요합니다. 두께가 커질수록 샘플 수가 늘어납니다: 1픽셀은 최대 9회, 8픽셀은 최대 289회입니다. 다수의 적에는 1~2픽셀을 권장합니다.
