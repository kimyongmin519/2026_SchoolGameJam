using UnityEngine;

namespace GDH
{
    [RequireComponent(typeof(LineRenderer))]
    public class ChargeEnemy : AbstractEnemy
    {
        [SerializeField] private float chargeDistance;
        [SerializeField] private float chargeCooldown;
        private float _currentTime;
        private LineRenderer _lineRenderer;
        protected override void Awake()
        {
            base.Awake();
            stateMachine.Add(new ChargeEnemyChargeState(this));
            _lineRenderer = GetComponent<LineRenderer>();
        }
        protected override void FixedUpdate()
        {
            if (stateMachine.Current.Type == EnemyStateType.Charge && !isMoving)
            {
                _lineRenderer.enabled = true;
                Vector2 targetPos = (Vector2)transform.position + moveDir * 25f;
                _lineRenderer.SetPosition(0, transform.position);
                _lineRenderer.SetPosition(1, targetPos);
            }
            else if (stateMachine.Current.Type != EnemyStateType.Charge)
                _lineRenderer.enabled = false;
            if (_currentTime > 0)
                _currentTime -= Time.deltaTime;
            base.FixedUpdate();
            // 죽은 적이 돌진 상태로 바뀌면 사망 처리가 끝나지 않는다.
            if (Health.IsDead) return;
            if (Vector2.Distance(target.position, transform.position) < chargeDistance && _currentTime <= 0)
            {
                _currentTime = chargeCooldown;
                stateMachine.Change(EnemyStateType.Charge);
            }
        }
    }
}
