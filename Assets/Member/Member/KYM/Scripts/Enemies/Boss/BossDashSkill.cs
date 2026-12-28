using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossDashSkill : BossAreaAttackSkill
    {
        [SerializeField, Min(0f)] private float _dashSpeed = 12f;

        private Vector2 _direction;

        protected override void OnExecute()
        {
            _direction = ((Vector2)Owner.Target.position - Owner.Body.position).normalized;
            ApplyDamage();
        }

        protected override void OnActiveTick(float deltaTime)
        {
            Owner.Movement.SetVelocity(_direction * _dashSpeed);
            ApplyDamage();
        }

        protected override void OnStopped(bool cancelled)
        {
            Owner.Movement.Stop();
        }
    }
}
