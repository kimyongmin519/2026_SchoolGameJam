using GGMLib.AnimateSystem;

namespace GDH
{
    // 모든 적 상태의 부모. Tick은 FixedUpdate마다 호출된다.
    public abstract class EnemyState
    {
        protected readonly AbstractEnemy enemy;

        protected EnemyState(AbstractEnemy enemy)
        {
            this.enemy = enemy;
        }

        public abstract EnemyStateType Type { get; }

        // 이 상태인 동안 켜 둘 Animator의 Bool 파라미터
        protected abstract AnimParamSO AnimParam { get; }

        public virtual void Enter()
        {
            enemy.SpriteAnimator.SetParam(AnimParam, true);
        }

        public virtual void OnUpdate(float deltaTime) { }

        public virtual void Exit()
        {
            enemy.SpriteAnimator.SetParam(AnimParam, false);
        }
    }
}
