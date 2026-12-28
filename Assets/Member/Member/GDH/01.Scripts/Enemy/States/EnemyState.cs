namespace GDH
{
    // 모든 적 상태의 부모. Tick은 FixedUpdate마다 호출된다.
    public abstract class EnemyState
    {
        protected readonly Enemy enemy;

        protected EnemyState(Enemy enemy)
        {
            this.enemy = enemy;
        }

        public abstract EnemyStateType Type { get; }
        public virtual void Enter() { }
        public virtual void OnUpdate(float deltaTime) { }
        public virtual void Exit() { }
    }
}
