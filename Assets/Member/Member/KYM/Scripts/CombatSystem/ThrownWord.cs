using System.Collections.Generic;
using UnityEngine;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public sealed class ThrownWord : MonoBehaviour
    {
        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>(32);
        private TextWeaponModule _inventory;
        private Transform _collector;
        private MeshRenderer _visual;
        private TextWeaponDamageModule _damage;
        private string _text;
        private float? _wordPower;
        private Vector2 _direction;
        private float _speed;
        private float _pickupRadius;
        private float _remainingDistance;
        private float _pickupAllowedAt;
        private LayerMask _wallLayers;
        private bool _stuck;
        private bool _collected;
        private float _damageMultiplier;
        private BossActor _attachedBoss;
        private Vector3 _attachmentOffset;
        private Vector3 _attachmentHitPoint;
        private Vector3 _attachmentHitNormal;
        private Quaternion _attachmentRotation;
        private float _tickRemaining;
        private float _tickInterval;
        private float _tickDamage;
        private int _sessionRevision;

        public bool IsStuck => _stuck;
        public string Text => _text;

        public void Initialize(TextWeaponModule inventory, Transform collector, TextMesh source,
            TextWeaponDamageModule damageSource, Vector2 direction, float speed,
            float pickupRadius, float maxDistance, LayerMask wallLayers, float damageMultiplier = 1f,
            float tickInterval = 0.5f, float tickDamageMultiplier = 0.2f)
        {
            _inventory = inventory;
            _sessionRevision = WordWeaponSession.Revision;
            _collector = collector;
            _text = inventory.CurrentText;
            _wordPower = inventory.CurrentPower;
            _direction = direction.normalized;
            _speed = speed;
            _pickupRadius = pickupRadius;
            _remainingDistance = maxDistance;
            _wallLayers = wallLayers;
            _damageMultiplier = Mathf.Max(0f, damageMultiplier);
            _tickInterval = Mathf.Max(0.05f, tickInterval);
            _tickRemaining = _tickInterval;
            _tickDamage = damageSource.BaseDamage * Mathf.Max(0f, tickDamageMultiplier);
            _pickupAllowedAt = Time.time + 0.25f;
            transform.SetPositionAndRotation(source.transform.position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg));
            TextMesh visual = Instantiate(source, transform);
            visual.name = "Thrown Text";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = source.transform.lossyScale;
            _visual = visual.GetComponent<MeshRenderer>();
            _visual.SetPropertyBlock(null);
            _damage = gameObject.AddComponent<TextWeaponDamageModule>();
            _damage.CopySettingsFrom(damageSource);
            _damage.BeginAttack();
            var trail = gameObject.AddComponent<WordSwingMeshTrail>();
            trail.InitializeFlight(this, _visual, inventory.GetComponent<WordSwingMeshTrail>());
        }

        private void FixedUpdate()
        {
            if (_collected || Time.timeScale <= 0f)
                return;
            if (_inventory == null || _collector == null || _sessionRevision != WordWeaponSession.Revision)
            {
                Destroy(gameObject);
                return;
            }
            if (_stuck)
            {
                FollowBoss();
                TryCollect();
                if (!_collected)
                    TickBossDamage();
                return;
            }

            float distance = Mathf.Min(_speed * Time.fixedDeltaTime, _remainingDistance);
            Bounds bounds = _visual.localBounds;
            Vector2 center = _visual.transform.TransformPoint(bounds.center);
            Vector3 scale = _visual.transform.lossyScale;
            Vector2 size = new Vector2(Mathf.Max(0.01f, Mathf.Abs(bounds.size.x * scale.x)),
                Mathf.Max(0.01f, Mathf.Abs(bounds.size.y * scale.y)));
            var filter = new ContactFilter2D();
            filter.SetLayerMask(~0);
            filter.useTriggers = true;
            _hits.Clear();
            Physics2D.BoxCast(center, size, transform.eulerAngles.z, _direction, filter, _hits, distance);
            bool hitWall = false;
            float wallDistance = distance;
            BossActor boss = null;
            Collider2D bossCollider = null;
            float bossDistance = float.PositiveInfinity;
            Vector2 bossPoint = center;
            Vector2 bossNormal = Vector2.zero;
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.collider == null || _damage.IsOwner(hit.collider) ||
                    hit.transform.IsChildOf(transform))
                    continue;
                if (!hit.collider.isTrigger && (_wallLayers.value & (1 << hit.collider.gameObject.layer)) != 0)
                {
                    hitWall = true;
                    wallDistance = Mathf.Min(wallDistance, hit.distance);
                }
                BossActor candidate = hit.collider.GetComponentInParent<BossActor>();
                if (candidate != null && !candidate.IsDead && hit.distance < bossDistance)
                {
                    boss = candidate;
                    bossCollider = hit.collider;
                    bossDistance = hit.distance;
                    bossPoint = hit.point;
                    bossNormal = hit.normal;
                }
            }
            bool attach = boss != null && (!hitWall || bossDistance < wallDistance);
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.collider == null || _damage.IsOwner(hit.collider) ||
                    hit.transform.IsChildOf(transform) || hitWall && hit.distance >= wallDistance ||
                    attach && hit.distance >= bossDistance)
                    continue;
                _damage.TryHit(hit.collider, _damageMultiplier, hit.point, hit.normal);
            }
            if (attach && _damage.TryHit(bossCollider, _damageMultiplier, bossPoint, bossNormal))
            {
                transform.position += (Vector3)(_direction * (bossDistance + 0.04f));
                Stick();
                // Keep the word outside the boss hierarchy so it survives the boss's destruction.
                if (boss != null && !boss.IsDead)
                {
                    _attachedBoss = boss;
                    _attachmentOffset = boss.transform.InverseTransformPoint(transform.position);
                    _attachmentHitPoint = boss.transform.InverseTransformPoint(
                        new Vector3(bossPoint.x, bossPoint.y, transform.position.z));
                    _attachmentHitNormal = boss.transform.InverseTransformDirection(
                        bossNormal.sqrMagnitude > .0001f ? bossNormal : -_direction);
                    _attachmentRotation = Quaternion.Inverse(boss.transform.rotation) * transform.rotation;
                }
                return;
            }
            if (hitWall)
            {
                // Embed the leading edge slightly into the wall, without passing through it.
                transform.position += (Vector3)(_direction * (wallDistance + 0.04f));
                Stick();
                return;
            }
            transform.position += (Vector3)(_direction * distance);
            _remainingDistance -= distance;
            // Keep words recoverable even when there is no wall in the flight direction.
            if (_remainingDistance <= 0f)
                Stick();
        }

        private void Stick()
        {
            _stuck = true;
            _damage.CancelAttack();
        }

        private void LateUpdate()
        {
            if (Time.timeScale > 0f && !_collected)
                FollowBoss();
        }

        private void FollowBoss()
        {
            if (_attachedBoss == null)
                return;
            if (_attachedBoss.IsDead || !_attachedBoss.gameObject.activeInHierarchy)
            {
                _attachedBoss = null;
                return;
            }
            transform.SetPositionAndRotation(_attachedBoss.transform.TransformPoint(_attachmentOffset),
                _attachedBoss.transform.rotation * _attachmentRotation);
        }

        private void TickBossDamage()
        {
            if (_attachedBoss == null || _attachedBoss.IsDead || !_attachedBoss.isActiveAndEnabled)
                return;
            _tickRemaining -= Time.fixedDeltaTime;
            if (_tickRemaining > 0f)
                return;
            _tickRemaining += _tickInterval;
            Transform surface = _attachedBoss.transform;
            PlayerDamageFeedback.Apply(_attachedBoss, _collector, _tickDamage, Vector2.zero,
                surface.TransformPoint(_attachmentHitPoint), surface.TransformDirection(_attachmentHitNormal));
        }

        private void TryCollect()
        {
            if (_sessionRevision != WordWeaponSession.Revision)
                return;
            if (Time.time < _pickupAllowedAt || !_inventory.isActiveAndEnabled ||
                !_collector.gameObject.activeInHierarchy)
                return;
            Vector3 closest = _visual.bounds.ClosestPoint(_collector.position);
            if (((Vector2)(closest - _collector.position)).sqrMagnitude > _pickupRadius * _pickupRadius)
                return;
            _collected = true;
            _inventory.AcquireWord(_text, _wordPower);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_collected || _sessionRevision != WordWeaponSession.Revision)
                return;
            _collected = true;
            WordWeaponSession.Inventory.Acquire(_text, _wordPower);
        }
    }
}
