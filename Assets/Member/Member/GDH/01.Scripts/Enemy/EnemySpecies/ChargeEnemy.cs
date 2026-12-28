using UnityEngine;

namespace GDH
{
    public class ChargeEnemy : AbstractEnemy
    {
        [SerializeField] private float chargeDistance;
        [SerializeField] private float chargeCooldown;
        private float _currentTime;
        protected override void Awake()
        {
            base.Awake();
            stateMachine.Add(new ChargeEnemyChargeState(this));
        }
        protected override void FixedUpdate()
        {
            if (_currentTime > 0)
                _currentTime -= Time.deltaTime;
            base.FixedUpdate();
            if (Vector2.Distance(target.position, transform.position) < chargeDistance && _currentTime <= 0)
            {
                _currentTime = chargeCooldown;
                stateMachine.Change(EnemyStateType.Charge);
            }
        }
    }
}
