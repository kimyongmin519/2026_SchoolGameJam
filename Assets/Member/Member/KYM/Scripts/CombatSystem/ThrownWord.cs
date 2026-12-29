using System.Collections.Generic;
using UnityEngine;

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
        private Vector2 _direction;
        private float _speed;
        private float _pickupRadius;
        private float _remainingDistance;
        private float _pickupAllowedAt;
        private LayerMask _wallLayers;
        private bool _stuck;
        private bool _collected;
        private float _damageMultiplier;

        public bool IsStuck => _stuck;
        public string Text => _text;

        public void Initialize(TextWeaponModule inventory, Transform collector, TextMesh source,
            TextWeaponDamageModule damageSource, Vector2 direction, float speed,
            float pickupRadius, float maxDistance, LayerMask wallLayers, float damageMultiplier = 1f)
        {
            _inventory = inventory;
            _collector = collector;
            _text = inventory.CurrentText;
            _direction = direction.normalized;
            _speed = speed;
            _pickupRadius = pickupRadius;
            _remainingDistance = maxDistance;
            _wallLayers = wallLayers;
            _damageMultiplier = Mathf.Max(0f, damageMultiplier);
            _pickupAllowedAt = Time.time + 0.25f;
            transform.SetPositionAndRotation(source.transform.position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg));
            TextMesh visual = Instantiate(source, transform);
            visual.name = "Thrown Text";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = source.transform.lossyScale;
            _visual = visual.GetComponent<MeshRenderer>();
            _damage = gameObject.AddComponent<TextWeaponDamageModule>();
            _damage.CopySettingsFrom(damageSource);
            _damage.BeginAttack();
        }

        private void FixedUpdate()
        {
            if (_collected || Time.timeScale <= 0f)
                return;
            if (_inventory == null || _collector == null)
            {
                Destroy(gameObject);
                return;
            }
            if (_stuck)
            {
                TryCollect();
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
            }
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.collider == null || _damage.IsOwner(hit.collider) ||
                    hit.transform.IsChildOf(transform) || hitWall && hit.distance >= wallDistance)
                    continue;
                _damage.TryHit(hit.collider, _damageMultiplier, hit.point);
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

        private void TryCollect()
        {
            if (Time.time < _pickupAllowedAt || !_inventory.isActiveAndEnabled ||
                !_collector.gameObject.activeInHierarchy)
                return;
            Vector3 closest = _visual.bounds.ClosestPoint(_collector.position);
            if (((Vector2)(closest - _collector.position)).sqrMagnitude > _pickupRadius * _pickupRadius)
                return;
            _collected = true;
            _inventory.SetText(_text);
            Destroy(gameObject);
        }
    }
}
