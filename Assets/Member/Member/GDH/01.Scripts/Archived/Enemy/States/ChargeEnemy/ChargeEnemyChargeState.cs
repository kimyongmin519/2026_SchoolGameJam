using GGMLib.AnimateSystem;
using UnityEngine;

namespace GDH
{
    public class ChargeEnemyChargeState : EnemyState
    {
        public ChargeEnemyChargeState(AbstractEnemy enemy) : base(enemy) { }
        public override EnemyStateType Type => EnemyStateType.Charge;
        protected override AnimParamSO AnimParam => enemy.Data.MoveParam;
        private float _currentTime;
        public override void Enter()
        {
            base.Enter();
            _currentTime = 0f;
            enemy.Stop();
        }
        public override void OnUpdate(float deltaTime)
        {
            _currentTime += deltaTime;

            EnemyStateType type = enemy.DecideNextState();
            if (type == EnemyStateType.Attack)
            {
                enemy.ChangeState(type);
                return;
            }
            if (_currentTime <= 0.75f)
                enemy.SetMoveDir(enemy.GetTargetDirection());
            else
                enemy.SetVelocity(enemy.MoveDir * enemy.MoveSpeed * 5);
            if (_currentTime >= 1.25f)
            {
                enemy.ChangeState(type);
            }
        }
    }
}
