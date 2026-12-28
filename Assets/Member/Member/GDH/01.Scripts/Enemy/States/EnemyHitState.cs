using UnityEngine;

namespace GDH
{
    /// <summary>경직되어 점점 느려지며 밀려난다. 경직 중 다시 맞으면 처음부터 다시 시작한다.</summary>
    public class EnemyHitState : EnemyState
    {
        private float elapsed;
        private Vector2 knockback;

        public EnemyHitState(Enemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Hit;

        public override void Enter()
        {
            elapsed = 0f;
            knockback = enemy.LastKnockback * enemy.Data.KnockbackMultiplier;
            enemy.SpriteAnimator.PlayOnce(enemy.Data.HitSprites, enemy.Data.HitDuration);
        }

        public override void OnUpdate(float deltaTime)
        {
            float progress = elapsed / enemy.Data.HitDuration;
            if (progress >= 1f)
            {
                enemy.ChangeState(enemy.DecideNextState());
                return;
            }

            enemy.SetVelocity(knockback * (1f - progress));
            elapsed += deltaTime;
        }

        public override void Exit()
        {
            enemy.Stop();
        }
    }
}
