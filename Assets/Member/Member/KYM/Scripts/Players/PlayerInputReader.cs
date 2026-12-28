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

        public Vector2 MoveInput { get; private set; }
        public Vector2 PointerScreenPosition { get; private set; }
        public bool HasPointerPosition { get; private set; }
        public event Action<Vector2> MoveChanged;
        public event Action<Vector2> PointerPositionChanged;

        private void Awake()
        {
            _controls = new Controls();
            _pointerPositionAction = new InputAction("PointerPosition", InputActionType.Value,
                "<Mouse>/position", expectedControlType: "Vector2");
        }

        private void OnEnable()
        {
            _controls.Player.Move.performed += HandleMove;
            _controls.Player.Move.canceled += HandleMove;
            _pointerPositionAction.performed += HandlePointerPosition;
            _controls.Player.Enable();
            _pointerPositionAction.Enable();
        }

        private void OnDisable()
        {
            _controls.Player.Disable();
            _pointerPositionAction.Disable();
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
