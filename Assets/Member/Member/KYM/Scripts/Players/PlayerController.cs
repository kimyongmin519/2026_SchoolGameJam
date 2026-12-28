using GGMLib.ModuleSystems;
using KYM.CombatSystem;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerController : ModuleOwner
    {
        [SerializeField] private Weapon _weapon;
        private PlayerInputReader _input;
        private PlayerMovementModule _movement;
        private AnimationSkillModule _skill;
        private PlayerRenderer _renderer;

        protected override void Awake()
        {
            base.Awake();
            _input = GetComponent<PlayerInputReader>();
            _movement = GetModule<PlayerMovementModule>();
            _skill = GetModule<AnimationSkillModule>();
            _renderer = GetModule<PlayerRenderer>();
            if (_weapon == null)
                _weapon = GetComponentInChildren<Weapon>();
        }

        private void OnEnable()
        {
            _input.MoveChanged += _movement.SetMoveInput;
            _input.SkillRequested += UseSkill;
            _input.WeaponSkillHeldChanged += SetWeaponSkillHeld;
            _input.PointerPositionChanged += _renderer.SetPointerScreenPosition;
            _movement.SetMoveInput(_input.MoveInput);
            if (_input.HasPointerPosition)
                _renderer.SetPointerScreenPosition(_input.PointerScreenPosition);
        }

        private void OnDisable()
        {
            _input.MoveChanged -= _movement.SetMoveInput;
            _input.SkillRequested -= UseSkill;
            _input.WeaponSkillHeldChanged -= SetWeaponSkillHeld;
            SetWeaponSkillHeld(false);
            _input.PointerPositionChanged -= _renderer.SetPointerScreenPosition;
            _movement.SetMoveInput(Vector2.zero);
            _renderer.ClearTarget();
        }

        public void UseSkill()
        {
            if (!isActiveAndEnabled)
                return;

            if (_weapon != null && (_weapon.IsChanging ||
                (_weapon.CurrentWeapon != null && _weapon.CurrentWeapon.SkillType == WeaponSkillType.PunchBarrage)))
                return;

            if (_weapon != null && _weapon.SupportsPrimaryAttack)
                _weapon.TryAttack();
            else
                _skill?.UseSkill();
        }

        private void SetWeaponSkillHeld(bool held)
        {
            if (_weapon != null)
                _weapon.SetSkillHeld(held && isActiveAndEnabled && !_renderer.IsPlayingAnimation);
        }
    }
}
