using KYM.CombatSystem;
using System;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>탄환 튕기기 연습용. 한 번에 하나씩 느린 탄환을 쏜다.</summary>
    public class TutorialShooter : MonoBehaviour
    {
        [SerializeField] private WordProjectileVisual projectilePrefab;
        [SerializeField] private string word = "탄환";
        [SerializeField, Min(0.1f)] private float speed = 4f;
        [Tooltip("탄환이 사라진 뒤 다음 탄환을 쏘기까지 기다리는 시간. 힘을 모을 시간보다 길어야 한다.")]
        [SerializeField, Min(0f)] private float interval = 2f;
        [Tooltip("목표가 이보다 가까우면 반응할 시간이 없으므로 쏘지 않는다.")]
        [SerializeField, Min(0f)] private float minDistance = 4f;
        [Tooltip("이만큼 날아간 탄환은 화면 밖으로 나간 것으로 보고 없앤다.")]
        [SerializeField, Min(1f)] private float maxDistance = 13f;

        private Transform _target;
        private Coroutine _shooting;

        /// <summary>튕겨 낸 탄환이 어딘가에 맞거나 화면 밖으로 나갔을 때.</summary>
        public event Action OnReflected;

        public bool IsTargetTooClose => _target != null && DistanceTo(_target) < minDistance;

        public void StartShooting(Transform target)
        {
            StopShooting();
            _target = target;
            _shooting = StartCoroutine(Shoot());
        }

        public void StopShooting()
        {
            if (_shooting != null) StopCoroutine(_shooting);
            _shooting = null;
        }

        private IEnumerator Shoot()
        {
            while (true)
            {
                yield return new WaitForSeconds(interval);
                while (IsTargetTooClose) yield return null;

                Projectile shot = Fire();
                bool reflected = false;
                while (shot != null)
                {
                    reflected |= shot.Owner != transform;
                    if (DistanceTo(shot.transform) > maxDistance) Destroy(shot.gameObject);
                    yield return null;
                }
                if (reflected) OnReflected?.Invoke();
            }
        }

        private Projectile Fire()
        {
            WordProjectileVisual visual = Instantiate(projectilePrefab, transform.position, Quaternion.identity, transform.parent);
            visual.SetWord(word);

            Projectile shot = visual.GetComponent<Projectile>();
            shot.Launch(transform, _target.position - transform.position);
            shot.ConfigureFlight(speed, 0f, speed, maxDistance / speed);
            return shot;
        }

        private float DistanceTo(Transform other) => Vector2.Distance(transform.position, other.position);
    }
}
