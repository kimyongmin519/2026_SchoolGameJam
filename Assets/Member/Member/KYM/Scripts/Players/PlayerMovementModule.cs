using System;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerMovementModule : MonoBehaviour, IModule
    {
        [SerializeField, Min(0f)] private float _moveSpeed = 5f;

        private Transform _ownerTransform;
        private Vector2 _moveDirection;
        private Vector2 _dashVelocity;
        private float _dashRemaining;

        public bool IsDashing => _dashRemaining > 0f;
        public event Action DashFinished;

        public void Initialize(ModuleOwner owner)
        {
            _ownerTransform = owner.transform;
        }

        public void SetMoveInput(Vector2 input)
        {
            // Keep diagonal movement at the same speed as horizontal/vertical movement.
            _moveDirection = Vector2.ClampMagnitude(input, 1f);
        }

        public bool TryStartDash(Vector2 direction, float distance, float duration)
        {
            if (!isActiveAndEnabled || _ownerTransform == null || IsDashing ||
                direction.sqrMagnitude <= 0f || distance <= 0f || duration <= 0f)
                return false;

            _dashVelocity = direction.normalized * (distance / duration);
            _dashRemaining = duration;
            return true;
        }

        public void CancelDash()
        {
            if (!IsDashing)
                return;

            _dashRemaining = 0f;
            _dashVelocity = Vector2.zero;
            DashFinished?.Invoke();
        }

        private void Update()
        {
            if (_ownerTransform == null)
                return;

            if (IsDashing)
            {
                // Clamp the final step so low frame rates cannot extend the dash distance.
                float step = Mathf.Min(Time.deltaTime, _dashRemaining);
                _ownerTransform.position += (Vector3)(_dashVelocity * step);
                _dashRemaining = Mathf.Max(0f, _dashRemaining - step);
                if (!IsDashing)
                {
                    _dashVelocity = Vector2.zero;
                    DashFinished?.Invoke();
                }
                return;
            }

            Vector3 displacement = new Vector3(_moveDirection.x, _moveDirection.y, 0f);
            _ownerTransform.position += displacement * (_moveSpeed * Time.deltaTime);
        }

        private void OnDisable()
        {
            CancelDash();
            _moveDirection = Vector2.zero;
        }
    }
}
