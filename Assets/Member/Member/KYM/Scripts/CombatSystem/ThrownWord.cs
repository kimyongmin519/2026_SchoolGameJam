using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using UnityEngine;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public sealed class ThrownWord : MonoBehaviour
    {
        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>(32);
        private readonly List<RaycastHit2D> _surfaceHits = new List<RaycastHit2D>(8);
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
        private GameEventChannelSO _soundChannel;
        private SoundClipSO _bossHitSound;
        private SoundClipSO _wallHitSound;

        public bool IsStuck => _stuck;
        public string Text => _text;

        public void Initialize(TextWeaponModule inventory, Transform collector, TextMesh source,
            TextWeaponDamageModule damageSource, Vector2 direction, float speed,
            float pickupRadius, float maxDistance, LayerMask wallLayers, float damageMultiplier = 1f,
            float tickInterval = 0.5f, float tickDamageMultiplier = 0.2f,
            GameEventChannelSO soundChannel = null, SoundClipSO bossHitSound = null,
            SoundClipSO wallHitSound = null)
        {
            _inventory = inventory;
            _soundChannel = soundChannel;
            _bossHitSound = bossHitSound;
            _wallHitSound = wallHitSound;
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
            if (attach)
                ResolveBossSurface(bossCollider, center, bossDistance, ref bossPoint, ref bossNormal);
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
                PlaceOnBossSurface(bossPoint, bossNormal, size);
                Stick();
                PlaySound(_bossHitSound);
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
                PlaySound(_wallHitSound);
                return;
            }
            transform.position += (Vector3)(_direction * distance);
            _remainingDistance -= distance;
            // Keep words recoverable even when there is no wall in the flight direction.
            if (_remainingDistance <= 0f)
                Stick();
        }

        private void ResolveBossSurface(Collider2D collider, Vector2 center, float hitDistance,
            ref Vector2 point, ref Vector2 normal)
        {
            if (hitDistance > 0.0001f && normal.sqrMagnitude > 0.0001f)
            {
                normal.Normalize();
                return;
            }

            // A cast starting inside the boss has no reliable surface point or normal.
            // Start outside its bounds and find the entry face in the throw direction.
            float reach = Vector2.Distance(center, collider.bounds.center)
                + collider.bounds.extents.magnitude + 1f;
            Vector2 origin = center - _direction * reach;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(1 << collider.gameObject.layer);
            filter.useTriggers = true;
            _surfaceHits.Clear();
            Physics2D.Raycast(origin, _direction, filter, _surfaceHits, reach * 2f);
            foreach (RaycastHit2D hit in _surfaceHits)
            {
                if (hit.collider != collider || hit.normal.sqrMagnitude < 0.0001f)
                    continue;
                point = hit.point;
                normal = hit.normal.normalized;
                return;
            }

            // A wide word can graze a collider even when its centre line misses it.
            point = collider.ClosestPoint(origin);
            normal = (origin - point).normalized;
        }

        private void PlaceOnBossSurface(Vector2 point, Vector2 normal, Vector2 size)
        {
            // Account for the text's pivot, rotation and length so only its edge embeds.
            float halfExtent = (Mathf.Abs(Vector2.Dot(normal, _visual.transform.right)) * size.x
                + Mathf.Abs(Vector2.Dot(normal, _visual.transform.up)) * size.y) * 0.5f;
            float embedDepth = Mathf.Min(0.04f, halfExtent * 0.2f);
            Vector2 targetCenter = point + normal * (halfExtent - embedDepth);
            Vector2 currentCenter = _visual.transform.TransformPoint(_visual.localBounds.center);
            transform.position += (Vector3)(targetCenter - currentCenter);
        }

        private void PlaySound(SoundClipSO clip)
        {
            if (_soundChannel != null && clip != null)
                _soundChannel.RaiseEvent(new PlaySoundEvent().Init(transform.position, clip));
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
