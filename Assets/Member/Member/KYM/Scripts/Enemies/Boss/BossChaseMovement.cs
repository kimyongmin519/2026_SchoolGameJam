using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossChaseMovement : BossMovementModule
    {
        [SerializeField, Min(0f)] private float _stopDistance = 1.5f;

        public override void Move(float deltaTime)
        {
            if (!isActiveAndEnabled || !Owner.HasTarget)
            {
                Stop();
                return;
            }
            Vector2 offset = (Vector2)Owner.Target.position - Owner.Body.position;
            float distance = Mathf.Max(0f, offset.magnitude - _stopDistance);
            SetVelocity(offset.normalized * Mathf.Min(Speed, distance / Mathf.Max(deltaTime, 0.0001f)));
        }
    }
}
