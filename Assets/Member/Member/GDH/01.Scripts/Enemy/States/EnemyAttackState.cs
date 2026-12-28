using GGMLib.AnimateSystem;

namespace GDH
{
    /// <summary>멈춰서 공격 동작을 하고, 정해진 시점에 한 번 피해를 준다.</summary>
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

            // Attack()의 결과로 상태가 바뀌었다면(반사 피해 등) 여기서 덮어쓰지 않는다.
            if (enemy.CurrentState != Type) return;

            if (hasAttacked && elapsed >= enemy.Data.AttackDuration)
                enemy.ChangeState(enemy.DecideNextState());
        }
    }
}
