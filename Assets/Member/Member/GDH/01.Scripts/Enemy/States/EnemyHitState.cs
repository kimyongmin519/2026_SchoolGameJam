using GGMLib.AnimateSystem;
using UnityEngine;

namespace GDH
{
    /// <summary>경직되어 점점 느려지며 밀려난다. 경직 중 다시 맞으면 처음부터 다시 시작한다.</summary>
    public class EnemyHitState : EnemyState
    {
        private float elapsed;
        private Vector2 knockback;

        public EnemyHitState(AbstractEnemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Hit;
        protected override AnimParamSO AnimParam => enemy.Data.HitParam;

        public override void Enter()
        {
            base.Enter();
            elapsed = 0f;
            knockback = enemy.LastKnockback * enemy.Data.KnockbackMultiplier;
        }

        public override void OnUpdate(float deltaTime)
        {
            float progress = elapsed / enemy.Data.HitDuration;
            if (progress >= 1.00f)
            {
                Debug.Log("test");
                enemy.ChangeState(enemy.DecideNextState());
                enemy.SpriteAnimator.SetColor(Color.white);
                return;
            }

            enemy.SpriteAnimator.SetColor(Color.red);
            enemy.SetVelocity(knockback * (1f - progress));
            elapsed += deltaTime;
        }

        public override void Exit()
        {
            base.Exit();
            enemy.Stop();
        }
    }
}
