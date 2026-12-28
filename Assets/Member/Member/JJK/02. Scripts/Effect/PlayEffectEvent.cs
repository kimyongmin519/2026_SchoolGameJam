using GGMLib.EventSystem;
using UnityEngine;

namespace JJK.Effect
{
    // 에셋에 숫자로 저장되므로 새 타입은 항상 맨 뒤에 추가할 것
    public enum EffectType
    {
        HitCircle,
        SwordSlash,
        HammerSlam,
        SpearThrust
    }

    // 사용법: effectChannel.RaiseEvent(new PlayEffectEvent(transform.position, Color.red));
    // 방향이 있는 이펙트: new PlayEffectEvent(position, color, EffectType.SwordSlash, attackDirection)
    public class PlayEffectEvent : GameEvent
    {
        public readonly Vector3 position;
        public readonly Color color;
        public readonly EffectType type;
        public readonly Vector2 direction;

        // direction을 생략하면 오른쪽을 향함
        public PlayEffectEvent(Vector3 position, Color color, EffectType type = EffectType.HitCircle, Vector2 direction = default)
        {
            this.position = position;
            this.color = color;
            this.type = type;
            this.direction = direction;
        }
    }
}
