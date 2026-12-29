using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [DefaultExecutionOrder(100)]
    public class BossFloatMotion : MonoBehaviour
    {
        [Tooltip("월드 좌표 기준 좌우 / 상하 부유 폭")]
        [SerializeField] private Vector2 _amplitude = new Vector2(0.12f, 0.25f);
        [Tooltip("상하 왕복에 걸리는 시간(초). 좌우는 두 배 느리게 움직입니다.")]
        [SerializeField, Min(0.1f)] private float _period = 2.5f;

        private Rigidbody2D _body;
        private Boss _boss;
        private Vector2 _appliedOffset;
        private float _phase;
        public bool IsSuspended { get; set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _boss = GetComponent<Boss>();
        }

        private void OnEnable()
        {
            _phase = 0f;
            _appliedOffset = Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (IsSuspended || !_body.simulated || (_boss != null && (!_boss.isActiveAndEnabled || _boss.IsDead)))
                return;

            _phase = Mathf.Repeat(_phase + Time.fixedDeltaTime * Mathf.PI * 2f / Mathf.Max(0.1f, _period),
                Mathf.PI * 4f);
            Vector2 offset = new Vector2(
                Mathf.Sin(_phase * 0.5f) * _amplitude.x,
                Mathf.Sin(_phase) * _amplitude.y);

            // Apply only the change in bobbing so existing movement and velocity are preserved.
            _body.position += offset - _appliedOffset;
            _appliedOffset = offset;
        }

        private void OnDisable()
        {
            if (_body != null)
                _body.position -= _appliedOffset;
            _appliedOffset = Vector2.zero;
        }
    }
}
