using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerInputReader : MonoBehaviour
    {
        private Controls _controls;
        private InputAction _pointerPositionAction;
        private InputAction _attackAction;
        private InputAction _dashAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }
        public bool HasPointerPosition { get; private set; }
        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> PointerPositionChanged;
        public event Action AttackRequested;
        public event Action DashRequested;

        private void Awake()
        {
            _controls = new Controls();
            _pointerPositionAction = new InputAction("PointerPosition", InputActionType.Value,
                "<Mouse>/position", expectedControlType: "Vector2");
            _attackAction = new InputAction("TextAttack", InputActionType.Button, "<Mouse>/leftButton");
            _dashAction = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            _dashAction.AddBinding("<Keyboard>/rightShift");
        }

        private void OnEnable()
        {
            _controls.Player.Move.performed += HandleMove;
            _controls.Player.Move.canceled += HandleMove;
            _pointerPositionAction.performed += HandlePointerPosition;
            _attackAction.performed += HandleAttack;
            _dashAction.performed += HandleDash;
            _attackAction.Enable();
            _controls.Player.Enable();
            _pointerPositionAction.Enable();
            _dashAction.Enable();
        }

        private void OnDisable()
        {
            _dashAction.Disable();
            _dashAction.performed -= HandleDash;
            _controls.Player.Disable();
            _pointerPositionAction.Disable();
            _attackAction.Disable();
            _attackAction.performed -= HandleAttack;
            _controls.Player.Move.performed -= HandleMove;
            _controls.Player.Move.canceled -= HandleMove;
            _pointerPositionAction.performed -= HandlePointerPosition;
            HasPointerPosition = false;
            MoveInput = Vector2.zero;
            MoveChanged?.Invoke(MoveInput);
        }

        private void OnDestroy()
        {
            _controls?.Dispose();
            _pointerPositionAction?.Dispose();
            _attackAction?.Dispose();
            _dashAction?.Dispose();
        }

        private void HandleDash(InputAction.CallbackContext context)
        {
            // Read the current action so movement and Shift pressed together use fresh input.
            MoveInput = _controls.Player.Move.ReadValue<Vector2>();
            MoveChanged?.Invoke(MoveInput);
            DashRequested?.Invoke();
        }

        private void HandleAttack(InputAction.CallbackContext context)
        {
            AttackRequested?.Invoke();
        }

        private void HandleMove(InputAction.CallbackContext context)
        {
            MoveInput = context.ReadValue<Vector2>();
            MoveChanged?.Invoke(MoveInput);
        }

        private void HandlePointerPosition(InputAction.CallbackContext context)
        {
            PointerScreenPosition = context.ReadValue<Vector2>();
            HasPointerPosition = true;
            PointerPositionChanged?.Invoke(PointerScreenPosition);
        }
    }
}
