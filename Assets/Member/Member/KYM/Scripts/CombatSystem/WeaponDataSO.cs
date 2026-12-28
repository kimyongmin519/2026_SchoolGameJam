using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using UnityEngine;

namespace KYM.CombatSystem
{
    public enum WeaponSkillType
    {
        None = 0,
        PunchBarrage = 1
    }

    [CreateAssetMenu(fileName = "WeaponData", menuName = "KYM/Combat/Weapon Data")]
    public class WeaponDataSO : ScriptableObject
    {
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Color _color = Color.white;
        [Tooltip("Resting weapon rotation relative to its parent hand, in Euler degrees. Use Z for 2D facing.")]
        [SerializeField] private Vector3 _equippedLocalEulerAngles;
        [SerializeField] private WeaponSkillType _skillType;
        [Tooltip("Animator state names/paths in combo order, played directly with Animator.Play. Empty uses the MeleeWeapon fallback array.")]
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();

        public Sprite Sprite => _sprite;
        public Color Color => _color;
        public Vector3 EquippedLocalEulerAngles => _equippedLocalEulerAngles;
        public Quaternion EquippedLocalRotation => Quaternion.Euler(_equippedLocalEulerAngles);
        public WeaponSkillType SkillType => _skillType;
        public IReadOnlyList<AnimParamSO> ComboAttacks => _comboAttacks ?? Array.Empty<AnimParamSO>();
    }
}
