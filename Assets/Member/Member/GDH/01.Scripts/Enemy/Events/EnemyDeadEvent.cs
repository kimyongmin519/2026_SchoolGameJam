using GGMLib.EventSystem;

namespace GDH
{
    /// <summary>
    /// 적이 죽는 순간 채널로 보내는 이벤트. 경험치 드랍, 킬 카운트용.
    /// 풀을 쓰면 Enemy가 곧 재사용되므로 필요한 값은 받은 자리에서 꺼내 쓴다.
    /// </summary>
    public class EnemyDeadEvent : GameEvent
    {
        public AbstractEnemy Enemy { get; }

        public EnemyDeadEvent(AbstractEnemy enemy)
        {
            Enemy = enemy;
        }
    }
}
