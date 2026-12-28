using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using UnityEngine;

namespace KYM.CombatSystem
{
    public enum WeaponAttackType
    {
        Melee = 0,
        Projectile = 1
    }

    public enum WeaponSkillType
    {
        None = 0,
        PunchBarrage = 1
    }

    public enum WeaponOverlapShape
    {
        Circle,
        Box,
        Capsule
    }

    [CreateAssetMenu(fileName = "WeaponData", menuName = "KYM/Combat/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Color _color = Color.white;
        [Tooltip("Resting weapon rotation relative to its parent hand, in Euler degrees. Use Z for 2D facing.")]
        [SerializeField] private Vector3 _equippedLocalEulerAngles;
        [SerializeField] private WeaponSkillType _skillType;
        [SerializeField] private WeaponAttackType _attackType;
        [Tooltip("Idle Animator state name/path, played with Animator.Play without locking attacks. Empty uses the renderer's default Idle.")]
        [SerializeField] private AnimParamSO _idleAnimation;
        [Tooltip("Animator state paths played directly with Animator.Play. Melee uses combo order; guns use the first entry. Empty melee data uses the component fallback array.")]
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();

        [Header("Damage")]
        [SerializeField, Min(0f)] private float _attackDamage = 5f;
        [SerializeField, Min(0f)] private float _knockbackForce = 1.5f;
        [Tooltip("Used when the attack clip has no AttackEventTrigger Animation Event.")]
        [SerializeField, Range(0f, 1f)] private float _attackHitNormalizedTime = 0.4f;
        [Tooltip("Rush damage cadence, independent of the number of visible fists.")]
        [SerializeField, Min(0.02f)] private float _rushDamageInterval = 0.1f;

        [Header("Projectile")]
        [SerializeField] private Bullet _bulletPrefab;
        [SerializeField, Min(0.01f)] private float _bulletSpeed = 18f;
        [SerializeField, Min(0.01f)] private float _bulletLifetime = 3f;

        [Header("Damage Overlap - world units, Visual +Y forward")]
        [SerializeField] private WeaponOverlapShape _overlapShape = WeaponOverlapShape.Box;
        [SerializeField] private Vector2 _overlapOffset = new Vector2(0f, 1f);
        [SerializeField] private Vector2 _overlapSize = new Vector2(1.8f, 1.4f);
        [SerializeField, Min(0.01f)] private float _overlapRadius = 1f;
        [SerializeField] private float _overlapAngle;
        [SerializeField] private CapsuleDirection2D _capsuleDirection = CapsuleDirection2D.Vertical;
        [SerializeField] private LayerMask _damageLayers = Physics2D.DefaultRaycastLayers;
        [SerializeField] private bool _hitTriggers = true;

        public Sprite Sprite => _sprite;
        public Color Color => _color;
        public Vector3 EquippedLocalEulerAngles => _equippedLocalEulerAngles;
        public Quaternion EquippedLocalRotation => Quaternion.Euler(_equippedLocalEulerAngles);
        public WeaponSkillType SkillType => _skillType;
        public WeaponAttackType AttackType => _attackType;
        public Bullet BulletPrefab => _bulletPrefab;
        public float BulletSpeed => Mathf.Max(0.01f, _bulletSpeed);
        public float BulletLifetime => Mathf.Max(0.01f, _bulletLifetime);
        public AnimParamSO IdleAnimation => _idleAnimation;
        public IReadOnlyList<AnimParamSO> ComboAttacks => _comboAttacks ?? Array.Empty<AnimParamSO>();
        public float AttackDamage => Mathf.Max(0f, _attackDamage);
        public float KnockbackForce => Mathf.Max(0f, _knockbackForce);
        public float AttackHitNormalizedTime => Mathf.Clamp01(_attackHitNormalizedTime);
        public float RushDamageInterval => Mathf.Max(0.02f, _rushDamageInterval);
        public WeaponOverlapShape OverlapShape => _overlapShape;
        public Vector2 OverlapOffset => _overlapOffset;
        public Vector2 OverlapSize => new Vector2(Mathf.Max(0.01f, _overlapSize.x), Mathf.Max(0.01f, _overlapSize.y));
        public float OverlapRadius => Mathf.Max(0.01f, _overlapRadius);
        public float OverlapAngle => _overlapAngle;
        public CapsuleDirection2D CapsuleDirection => _capsuleDirection;
        public LayerMask DamageLayers => _damageLayers;
        public bool HitTriggers => _hitTriggers;
    }
}
