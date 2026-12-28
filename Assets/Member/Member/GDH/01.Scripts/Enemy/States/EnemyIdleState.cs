namespace GDH
{
    /// <summary>제자리 대기. 대상이 없거나, 사거리 안에서 공격 쿨타임을 기다리는 상태.</summary>
    public class EnemyIdleState : EnemyState
    {
        public EnemyIdleState(Enemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Idle;

        public override void Enter()
        {
            enemy.SpriteAnimator.PlayLoop(enemy.Data.IdleSprites, enemy.Data.LoopFps);
        }

        public override void OnUpdate(float deltaTime)
        {
            enemy.Stop();

            EnemyStateType next = enemy.DecideNextState();
            if (next != Type) enemy.ChangeState(next);
        }
    }
}
