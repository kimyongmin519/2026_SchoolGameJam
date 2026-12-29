using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossOrbitMovement : BossMovementModule
    {
        [SerializeField, Min(0f)] private float _radius = 4f;
        [SerializeField, Min(0f)] private float _radialCorrection = 2f;
        [SerializeField] private bool _clockwise;

        public override void Move(float deltaTime)
        {
            if (!isActiveAndEnabled || !Owner.HasTarget)
            {
                Stop();
                return;
            }
            Vector2 offset = (Vector2)Owner.Target.position - Owner.Body.position;
            float distance = offset.magnitude;
            Vector2 inward = distance > 0.001f ? offset / distance : Vector2.right;
            Vector2 tangent = new Vector2(-inward.y, inward.x) * (_clockwise ? 1f : -1f);
            Vector2 velocity = tangent * Speed + inward * ((distance - _radius) * _radialCorrection);
            SetVelocity(Vector2.ClampMagnitude(velocity, Speed));
        }
    }
}
