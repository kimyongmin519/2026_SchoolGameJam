using KYM.CombatSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class SpikeBossPassives : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _seekerSpeed = 2f;
        private Boss _boss;
        private BossReflectMovement _movement;
        private BossPlayerChargeSkill _charge;
        private BossPhaseModule _phases;
        private Projectile _prefab;
        private Projectile _seeker;

        private void Awake()
        {
            _boss = GetComponent<Boss>();
            _movement = GetComponentInChildren<BossReflectMovement>(true);
            _charge = GetComponentInChildren<BossPlayerChargeSkill>(true);
            _phases = GetComponentInChildren<BossPhaseModule>(true);
            _prefab = GetComponentInChildren<BossSpikeBurstSkill>(true).SpikePrefab;
        }

        private void OnEnable()
        {
            _movement.Reflected += OnReflected;
            _charge.WallImpacted += FireBurst;
            _phases.PhaseChanged += OnPhaseChanged;
            OnPhaseChanged(_phases.CurrentPhase);
        }

        private void OnReflected(Vector2 direction) => FireBurst();

        private void FireBurst()
        {
            float offset = Random.Range(0f, 60f);
            for (int i = 0; i < 6; i++)
            {
                float angle = (offset + i * 60f) * Mathf.Deg2Rad;
                Spawn(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
        }

        private Projectile Spawn(Vector2 direction)
        {
            Projectile spike = Instantiate(_prefab, _boss.transform.position, Quaternion.identity);
            spike.gameObject.SetActive(true);
            spike.Launch(_boss.transform, direction);
            return spike;
        }

        private void OnPhaseChanged(int phase)
        {
            if (phase == 2 && _seeker == null && !_boss.IsDead)
            {
                _seeker = Spawn(Vector2.right);
                _seeker.BeginPursuit(_boss, _seekerSpeed);
            }
        }

        private void OnDisable()
        {
            _movement.Reflected -= OnReflected;
            _charge.WallImpacted -= FireBurst;
            _phases.PhaseChanged -= OnPhaseChanged;
            if (_seeker != null)
            {
                _seeker.gameObject.SetActive(false);
                Destroy(_seeker.gameObject);
                _seeker = null;
            }
        }
    }
}
