using System;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>
    /// 무기 연습용 허수아비. 맞으면 흔들리기만 하고 쓰러지지 않는다.
    /// 던진 단어는 Boss에게만 박히므로, 움직이지도 공격하지도 않는 Boss를 함께 달아 둔다.
    /// </summary>
    [RequireComponent(typeof(HealthModule))]
    public class TutorialDummy : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField, Min(0.01f)] private float shakeDuration = 0.25f;
        [SerializeField, Min(0f)] private float shakeAngle = 12f;

        private HealthModule _health;
        private Coroutine _shaking;

        public event Action OnHit;

        private void Awake() => _health = GetComponent<HealthModule>();
        private void OnEnable() => _health.OnDamaged += HandleDamaged;

        private void OnDisable()
        {
            _health.OnDamaged -= HandleDamaged;
            _shaking = null;
            visual.localRotation = Quaternion.identity;
        }

        private void HandleDamaged(float damage, Vector2 knockback)
        {
            if (_shaking != null) StopCoroutine(_shaking);
            _shaking = StartCoroutine(Shake());
            OnHit?.Invoke();
        }

        private IEnumerator Shake()
        {
            for (float time = 0f; time < shakeDuration; time += Time.deltaTime)
            {
                float left = 1f - time / shakeDuration;
                float angle = Mathf.Sin(time / shakeDuration * Mathf.PI * 4f) * shakeAngle * left;
                visual.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            visual.localRotation = Quaternion.identity;
            _shaking = null;
        }
    }
}
