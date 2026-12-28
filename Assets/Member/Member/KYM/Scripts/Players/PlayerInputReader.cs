using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerInputReader : MonoBehaviour
    {
        private Controls _controls;
        private InputAction _temporarySkillAction;
        private InputAction _pointerPositionAction;
        private InputAction _weaponSkillAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }
        public bool HasPointerPosition { get; private set; }
        public bool IsWeaponSkillHeld { get; private set; }
        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> PointerPositionChanged;
        public event Action SkillRequested;
        public event Action<bool> WeaponSkillHeldChanged;

        private void Awake()
        {
            _controls = new Controls();
            // Temporary binding: gameplay skills do not depend on this action.
            _temporarySkillAction = new InputAction("TemporarySkill", InputActionType.Button,
                "<Mouse>/leftButton");
            _pointerPositionAction = new InputAction("PointerPosition", InputActionType.Value,
                "<Mouse>/position", expectedControlType: "Vector2");
            _weaponSkillAction = new InputAction("WeaponSkill", InputActionType.Button, "<Keyboard>/e");
        }

        private void OnEnable()
        {
            _controls.Player.Move.performed += HandleMove;
            _controls.Player.Move.canceled += HandleMove;
            _temporarySkillAction.performed += HandleSkill;
            _pointerPositionAction.performed += HandlePointerPosition;
            _weaponSkillAction.performed += HandleWeaponSkill;
            _weaponSkillAction.canceled += HandleWeaponSkill;
            _controls.Player.Enable();
            _temporarySkillAction.Enable();
            _pointerPositionAction.Enable();
            _weaponSkillAction.Enable();
        }

        private void OnDisable()
        {
            _controls.Player.Disable();
            _temporarySkillAction.Disable();
            _pointerPositionAction.Disable();
            _weaponSkillAction.Disable();
            _controls.Player.Move.performed -= HandleMove;
            _controls.Player.Move.canceled -= HandleMove;
            _temporarySkillAction.performed -= HandleSkill;
            _pointerPositionAction.performed -= HandlePointerPosition;
            _weaponSkillAction.performed -= HandleWeaponSkill;
            _weaponSkillAction.canceled -= HandleWeaponSkill;
            IsWeaponSkillHeld = false;
            WeaponSkillHeldChanged?.Invoke(false);
            HasPointerPosition = false;
            MoveInput = Vector2.zero;
            MoveChanged?.Invoke(MoveInput);
        }

        private void OnDestroy()
        {
            _controls?.Dispose();
            _temporarySkillAction?.Dispose();
            _pointerPositionAction?.Dispose();
            _weaponSkillAction?.Dispose();
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            MoveInput = context.ReadValue<Vector2>();
            MoveChanged?.Invoke(MoveInput);
        }

        private void HandleSkill(InputAction.CallbackContext context)
        {
            SkillRequested?.Invoke();
        }

        private void HandleWeaponSkill(InputAction.CallbackContext context)
        {
            IsWeaponSkillHeld = context.ReadValueAsButton();
            WeaponSkillHeldChanged?.Invoke(IsWeaponSkillHeld);
        }

        private void HandlePointerPosition(InputAction.CallbackContext context)
        {
            PointerScreenPosition = context.ReadValue<Vector2>();
            HasPointerPosition = true;
            PointerPositionChanged?.Invoke(PointerScreenPosition);
        }
    }
}
