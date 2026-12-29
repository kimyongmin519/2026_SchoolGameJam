using System.Collections.Generic;

namespace GDH
{
    /// <summary>상태를 보관하고 전환한다. 상태 객체는 한 번만 만들어 재사용한다.</summary>
    public class EnemyStateMachine
    {
        private readonly Dictionary<EnemyStateType, EnemyState> states = new();

        public EnemyState Current { get; private set; }

        public void Add(EnemyState state)
        {
            states[state.Type] = state;
        }

        /// <summary>같은 상태로 전환하면 그 상태를 처음부터 다시 시작한다.</summary>
        public void Change(EnemyStateType type)
        {
            Current?.Exit();
            Current = states[type];
            Current.Enter();
        }

        public void Update(float deltaTime)
        {
            Current?.OnUpdate(deltaTime);
        }
    }
}
