using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    public class BossFaceLook : MonoBehaviour
    {
        [Tooltip("비워 두면 부모 Boss의 플레이어 타깃을 사용합니다.")]
        [SerializeField] private Transform _target;
        [Tooltip("기본 로컬 위치에서 움직일 수 있는 좌우 / 상하 최대 거리")]
        [SerializeField] private Vector2 _maxOffset = new Vector2(0.035f, 0.025f);
        [Tooltip("최대 이동량에 도달하는 플레이어와의 월드 거리")]
        [SerializeField, Min(0.01f)] private float _fullLookDistance = 3f;
        [SerializeField, Min(0f)] private float _followSpeed = 12f;

        private Boss _boss;
        private Vector3 _restPosition;
        private Vector3 _offset;

        private void Awake()
        {
            _boss = GetComponentInParent<Boss>();
        }

        private void OnEnable()
        {
            _restPosition = transform.localPosition;
            _offset = Vector3.zero;
        }

        private void LateUpdate()
        {
            Transform target = _target;
            if (target == null && _boss != null && _boss.isActiveAndEnabled && !_boss.IsDead && _boss.HasTarget)
                target = _boss.Target;

            Vector3 desiredOffset = Vector3.zero;
            if (target != null && target.gameObject.activeInHierarchy)
            {
                Transform parent = transform.parent;
                Vector3 origin = parent != null ? parent.TransformPoint(_restPosition) : _restPosition;
                Vector3 worldDirection = target.position - origin;
                worldDirection.z = 0f;
                float strength = Mathf.Clamp01(worldDirection.magnitude / Mathf.Max(0.01f, _fullLookDistance));
                Vector3 localDirection = parent != null ? parent.InverseTransformVector(worldDirection) : worldDirection;
                Vector2 direction = new Vector2(localDirection.x, localDirection.y).normalized;
                desiredOffset = new Vector3(direction.x * _maxOffset.x, direction.y * _maxOffset.y, 0f) * strength;
            }

            float blend = 1f - Mathf.Exp(-Mathf.Max(0f, _followSpeed) * Time.deltaTime);
            _offset = Vector3.Lerp(_offset, desiredOffset, blend);
            transform.localPosition = _restPosition + _offset;
        }

        private void OnDisable()
        {
            transform.localPosition = _restPosition;
            _offset = Vector3.zero;
        }
    }
}
