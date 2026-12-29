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
        private InputAction _throwAction;
        private InputAction _dashAction;

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }
        public bool HasPointerPosition { get; private set; }
        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> PointerPositionChanged;
        public event Action AttackRequested;
        public event Action AttackChargeStarted;
        public event Action AttackCanceled;
        public event Action ThrowRequested;
        public event Action ThrowChargeStarted;
        public event Action ThrowCanceled;
        public event Action DashRequested;

        private void Awake()
        {
            _controls = new Controls();
            _pointerPositionAction = new InputAction("PointerPosition", InputActionType.Value,
                "<Mouse>/position", expectedControlType: "Vector2");
            _attackAction = new InputAction("TextAttack", InputActionType.Button, "<Mouse>/leftButton");
            _throwAction = new InputAction("ThrowWord", InputActionType.Button, "<Mouse>/rightButton");
            _dashAction = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
            _dashAction.AddBinding("<Keyboard>/rightShift");
        }

        private void OnEnable()
        {
            _controls.Player.Move.performed += HandleMove;
            _controls.Player.Move.canceled += HandleMove;
            _pointerPositionAction.performed += HandlePointerPosition;
            _attackAction.started += HandleAttackStart;
            _attackAction.canceled += HandleAttack;
            _throwAction.started += HandleThrowChargeStarted;
            _throwAction.canceled += HandleThrow;
            _dashAction.performed += HandleDash;
            _attackAction.Enable();
            _throwAction.Enable();
            _controls.Player.Enable();
            _pointerPositionAction.Enable();
            _dashAction.Enable();
        }

        private void OnDisable()
        {
            _attackAction.started -= HandleAttackStart;
            _attackAction.canceled -= HandleAttack;
            AttackCanceled?.Invoke();
            // Disabling an action also sends canceled; never turn that into a throw.
            _throwAction.started -= HandleThrowChargeStarted;
            _throwAction.canceled -= HandleThrow;
            ThrowCanceled?.Invoke();
            _dashAction.Disable();
            _dashAction.performed -= HandleDash;
            _controls.Player.Disable();
            _pointerPositionAction.Disable();
            _attackAction.Disable();
            _throwAction.Disable();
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
            _throwAction?.Dispose();
            _dashAction?.Dispose();
        }

        private void HandleDash(InputAction.CallbackContext context)
        {
            // Read fresh movement when Shift and a direction are pressed together.
            MoveInput = _controls.Player.Move.ReadValue<Vector2>();
            MoveChanged?.Invoke(MoveInput);
            DashRequested?.Invoke();
        }

        private void HandleAttack(InputAction.CallbackContext context)
        {
            RefreshPointerPosition();
            AttackRequested?.Invoke();
        }

        private void HandleAttackStart(InputAction.CallbackContext context)
        {
            RefreshPointerPosition();
            AttackChargeStarted?.Invoke();
        }

        private void HandleThrow(InputAction.CallbackContext context)
        {
            RefreshPointerPosition();
            ThrowRequested?.Invoke();
        }

        private void HandleThrowChargeStarted(InputAction.CallbackContext context)
        {
            RefreshPointerPosition();
            ThrowChargeStarted?.Invoke();
        }

        private void RefreshPointerPosition()
        {
            PointerScreenPosition = _pointerPositionAction.ReadValue<Vector2>();
            HasPointerPosition = true;
            PointerPositionChanged?.Invoke(PointerScreenPosition);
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
