using GGMLib.AnimateSystem;

namespace GDH
{
    public class EnemyAttackState : EnemyState
    {
        private float elapsed;
        private bool hasAttacked;

        public EnemyAttackState(AbstractEnemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Attack;
        protected override AnimParamSO AnimParam => enemy.Data.AttackParam;

        public override void Enter()
        {
            base.Enter();
            elapsed = 0f;
            hasAttacked = false;
            enemy.LookAtTarget();
        }

        public override void OnUpdate(float deltaTime)
        {
            enemy.Stop();
            elapsed += deltaTime;

            if (!hasAttacked && elapsed >= enemy.Data.AttackDuration * enemy.Data.AttackHitTiming)
            {
                hasAttacked = true;
                enemy.Attack();
            }

            if (enemy.CurrentState != Type) return;

            if (hasAttacked && elapsed >= enemy.Data.AttackDuration)
                enemy.ChangeState(enemy.DecideNextState());
        }
    }
}
