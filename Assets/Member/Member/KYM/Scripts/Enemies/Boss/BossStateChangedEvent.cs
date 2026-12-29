using GGMLib.EventSystem;

namespace KYM.Enemies.Bosses
{
    public class BossStateChangedEvent : GameEvent
    {
        public Boss Boss { get; }
        public BossStateType State { get; }

        public BossStateChangedEvent(Boss boss, BossStateType state)
        {
            Boss = boss;
            State = state;
        }
    }
}
