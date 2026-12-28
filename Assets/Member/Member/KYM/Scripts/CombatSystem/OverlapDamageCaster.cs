using System;
using System.Collections.Generic;
using GDH;
using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class OverlapDamageCaster : MonoBehaviour, IModule
    {
        [Tooltip("Visual (+Y forward). Empty finds the wielder's PlayerRenderer. Range ignores hand/weapon scale.")]
        [SerializeField] private Transform _castOrigin;

        private readonly List<Collider2D> _results = new List<Collider2D>(32);
        private readonly HashSet<IDamagable> _damagedTargets = new HashSet<IDamagable>();
        private Weapon _weapon;
        private WeaponDataSO _attackWeapon;
        private Transform _ownerRoot;
        private bool _attackActive;
        private bool _isCasting;
        private int _attackVersion;

        public event Action<IDamagable, float> DamageDealt;

        public void Initialize(ModuleOwner owner)
        {
            if (!(owner is Weapon weapon))
                return;
            _weapon = weapon;
            ModuleOwner wielder = transform.parent != null ? transform.parent.GetComponentInParent<ModuleOwner>() : null;
            _ownerRoot = wielder != null ? wielder.transform : weapon.transform;
            if (_castOrigin == null)
            {
                PlayerRenderer visual = weapon.GetComponentInParent<PlayerRenderer>();
                _castOrigin = visual != null ? visual.transform : _ownerRoot;
            }
        }

        public void BeginAttack()
        {
            _attackVersion++;
            _attackWeapon = _weapon != null ? _weapon.AttackWeapon : null;
            _damagedTargets.Clear();
            _attackActive = _attackWeapon != null;
        }

        public void CancelAttack()
        {
            _attackVersion++;
            _attackActive = false;
            _attackWeapon = null;
            _damagedTargets.Clear();
        }

        /// <summary>One overlap query. Repeated calls in the same attack cannot damage a receiver twice.</summary>
        public int Cast()
        {
            if (_isCasting || !isActiveAndEnabled || !_attackActive || _weapon == null ||
                !_weapon.isActiveAndEnabled || _attackWeapon != _weapon.AttackWeapon ||
                _castOrigin == null || _attackWeapon.AttackDamage <= 0f)
                return 0;

            _isCasting = true;
            int version = _attackVersion;
            WeaponDataSO data = _attackWeapon;
            int damaged = 0;
            try
            {
                Vector2 center = _castOrigin.position + _castOrigin.rotation * (Vector3)data.OverlapOffset;
                float angle = _castOrigin.eulerAngles.z + data.OverlapAngle;
                var filter = new ContactFilter2D();
                filter.SetLayerMask(data.DamageLayers);
                filter.useTriggers = data.HitTriggers;
                _results.Clear();
                switch (data.OverlapShape)
                {
                    case WeaponOverlapShape.Circle:
                        Physics2D.OverlapCircle(center, data.OverlapRadius, filter, _results);
                        break;
                    case WeaponOverlapShape.Box:
                        Physics2D.OverlapBox(center, data.OverlapSize, angle, filter, _results);
                        break;
                    case WeaponOverlapShape.Capsule:
                        Physics2D.OverlapCapsule(center, data.OverlapSize, data.CapsuleDirection, angle, filter, _results);
                        break;
                }

                foreach (Collider2D collider in _results)
                {
                    // Death/feedback listeners may disable or change the attacking weapon.
                    if (version != _attackVersion || !_attackActive || !_weapon.isActiveAndEnabled ||
                        data != _weapon.AttackWeapon)
                        break;
                    if (!TryResolveTarget(collider, out IDamagable target) || !_damagedTargets.Add(target))
                        continue;

                    Vector2 direction = (Vector2)collider.bounds.center - (Vector2)_castOrigin.position;
                    if (direction.sqrMagnitude < 0.0001f)
                        direction = _castOrigin.up;
                    target.TakeDamage(data.AttackDamage, direction.normalized * data.KnockbackForce);
                    damaged++;
                    DamageDealt?.Invoke(target, data.AttackDamage);
                }
                return damaged;
            }
            finally
            {
                _isCasting = false;
            }
        }

        private bool TryResolveTarget(Collider2D collider, out IDamagable target)
        {
            target = null;
            if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy ||
                collider.transform.IsChildOf(_ownerRoot))
                return false;

            target = collider.GetComponentInParent<IDamagable>();
            if (target == null)
            {
                // Team enemies keep HealthModule on a sibling child of the collider.
                ModuleOwner owner = collider.GetComponentInParent<ModuleOwner>();
                if (owner != null)
                {
                    if (owner.transform.IsChildOf(_ownerRoot))
                        return false;
                    target = owner.GetComponentInChildren<IDamagable>();
                }
                else if (collider.attachedRigidbody != null)
                {
                    target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
                }
            }

            if (target == null || target is UnityEngine.Object unityObject && unityObject == null)
                return false;
            if (target is Component receiver &&
                (!receiver.gameObject.activeInHierarchy || receiver.transform.IsChildOf(_ownerRoot)))
                return false;
            return !target.IsDead;
        }

        private void OnDisable()
        {
            CancelAttack();
        }

        private void OnDrawGizmosSelected()
        {
            Weapon weapon = _weapon != null ? _weapon : GetComponent<Weapon>();
            WeaponDataSO data = weapon != null
                ? (Application.isPlaying ? weapon.CurrentWeapon ?? weapon.InitialWeapon : weapon.InitialWeapon)
                : null;
            if (data == null)
                return;
            Transform origin = _castOrigin;
            if (origin == null)
            {
                PlayerRenderer visual = GetComponentInParent<PlayerRenderer>();
                origin = visual != null ? visual.transform : transform;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Vector3 center = origin.position + origin.rotation * (Vector3)data.OverlapOffset;
            Quaternion rotation = origin.rotation * Quaternion.Euler(0f, 0f, data.OverlapAngle);
            Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
            Gizmos.color = new Color(1f, 0.45f, 0.1f, 1f);
            if (data.OverlapShape == WeaponOverlapShape.Circle)
                DrawArc(Vector2.zero, data.OverlapRadius, 0f, 360f);
            else if (data.OverlapShape == WeaponOverlapShape.Box)
                Gizmos.DrawWireCube(Vector3.zero, data.OverlapSize);
            else
            {
                Vector2 size = data.OverlapSize;
                if (data.CapsuleDirection == CapsuleDirection2D.Horizontal)
                {
                    Gizmos.matrix *= Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f));
                    size = new Vector2(size.y, size.x);
                }
                float radius = Mathf.Min(size.x, size.y) * 0.5f;
                float straight = Mathf.Max(0f, size.y * 0.5f - radius);
                DrawArc(Vector2.up * straight, radius, 0f, 180f);
                DrawArc(Vector2.down * straight, radius, 180f, 360f);
                Gizmos.DrawLine(new Vector3(radius, -straight, 0f), new Vector3(radius, straight, 0f));
                Gizmos.DrawLine(new Vector3(-radius, -straight, 0f), new Vector3(-radius, straight, 0f));
            }
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        private static void DrawArc(Vector2 center, float radius, float start, float end)
        {
            const int segments = 24;
            Vector3 previous = center + new Vector2(Mathf.Cos(start * Mathf.Deg2Rad), Mathf.Sin(start * Mathf.Deg2Rad)) * radius;
            for (int i = 1; i <= segments; i++)
            {
                float angle = Mathf.Lerp(start, end, (float)i / segments) * Mathf.Deg2Rad;
                Vector3 next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
