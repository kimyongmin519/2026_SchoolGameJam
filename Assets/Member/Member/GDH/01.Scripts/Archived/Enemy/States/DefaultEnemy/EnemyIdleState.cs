using GGMLib.AnimateSystem;

namespace GDH
{
    /// <summary>제자리 대기. 대상이 없거나, 사거리 안에서 공격 쿨타임을 기다리는 상태.</summary>
    public class EnemyIdleState : EnemyState
    {
        public EnemyIdleState(AbstractEnemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Idle;
        protected override AnimParamSO AnimParam => enemy.Data.IdleParam;

        public override void OnUpdate(float deltaTime)
        {
            enemy.Stop();

            EnemyStateType next = enemy.DecideNextState();
            if (next != Type) enemy.ChangeState(next);
        }
    }
}
