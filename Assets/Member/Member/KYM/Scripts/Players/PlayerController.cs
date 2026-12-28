using GGMLib.ModuleSystems;
using KYM.CombatSystem;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovementModule), typeof(AnimationSkillModule))]
    [RequireComponent(typeof(PlayerRenderer))]
    public class PlayerController : ModuleOwner
    {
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
        }

        private void OnEnable()
        {
            _input.MoveChanged += _movement.SetMoveInput;
            _input.SkillRequested += UseSkill;
            _input.PointerPositionChanged += _renderer.SetPointerScreenPosition;
            _movement.SetMoveInput(_input.MoveInput);
            if (_input.HasPointerPosition)
                _renderer.SetPointerScreenPosition(_input.PointerScreenPosition);
        }

        private void OnDisable()
        {
            _input.MoveChanged -= _movement.SetMoveInput;
            _input.SkillRequested -= UseSkill;
            _input.PointerPositionChanged -= _renderer.SetPointerScreenPosition;
            _movement.SetMoveInput(Vector2.zero);
            _renderer.ClearTarget();
        }

        public void UseSkill()
        {
            if (isActiveAndEnabled)
                _skill.UseSkill();
        }
    }
}
