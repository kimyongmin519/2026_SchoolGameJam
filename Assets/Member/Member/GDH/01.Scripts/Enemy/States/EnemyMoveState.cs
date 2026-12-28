namespace GDH
{
    /// <summary>대상을 향해 직선으로 쫓아간다.</summary>
    public class EnemyMoveState : EnemyState
    {
        public EnemyMoveState(Enemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Move;

        public override void Enter()
        {
            enemy.SpriteAnimator.PlayLoop(enemy.Data.MoveSprites, enemy.Data.LoopFps);
        }

        public override void OnUpdate(float deltaTime)
        {
            EnemyStateType next = enemy.DecideNextState();
            if (next != Type)
            {
                enemy.ChangeState(next);
                return;
            }

            enemy.MoveToTarget();
        }

        public override void Exit()
        {
            enemy.Stop();
        }
    }
}
