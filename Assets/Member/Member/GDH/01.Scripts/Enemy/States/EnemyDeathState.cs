using GGMLib.AnimateSystem;

namespace GDH
{
    /// <summary>충돌을 끄고 사망 연출을 보여준 뒤 적을 제거한다.</summary>
    public class EnemyDeathState : EnemyState
    {
        private float elapsed;
        private bool isReleased;

        public EnemyDeathState(AbstractEnemy enemy) : base(enemy) { }

        public override EnemyStateType Type => EnemyStateType.Death;
        protected override AnimParamSO AnimParam => enemy.Data.DeathParam;

        public override void Enter()
        {
            base.Enter();
            elapsed = 0f;
            isReleased = false;
            enemy.Stop();
            enemy.SetPhysicsActive(false);
        }

        public override void OnUpdate(float deltaTime)
        {
            elapsed += deltaTime;
            if (isReleased || elapsed < enemy.Data.DeathDuration) return;

            isReleased = true;
            enemy.Release();
        }
    }
}
