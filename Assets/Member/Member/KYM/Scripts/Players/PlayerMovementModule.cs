using System;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerMovementModule : MonoBehaviour, IModule
    {
        [SerializeField, Min(0f)] private float _moveSpeed = 5f;
        [SerializeField, Min(0.01f)] private float _knockbackDuration = 0.2f;

        private Rigidbody2D _body;
        private Vector2 _moveDirection;
        private Vector2 _dashVelocity;
        private float _dashRemaining;
        private Vector2 _knockbackVelocity;
        private float _knockbackRemaining;

        public bool IsDashing => _dashRemaining > 0f;
        public event Action DashStarted;
        public event Action DashFinished;

        public void Initialize(ModuleOwner owner)
        {
            _body = owner.GetComponent<Rigidbody2D>();
            if (_body == null)
                _body = owner.gameObject.AddComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        public void SetMoveInput(Vector2 input)
        {
            // Keep diagonal movement at the same speed as horizontal/vertical movement.
            _moveDirection = Vector2.ClampMagnitude(input, 1f);
            if (_body != null && !IsDashing && _moveDirection == Vector2.zero)
                _body.linearVelocity = Vector2.zero;
        }

        public bool TryStartDash(Vector2 direction, float distance, float duration)
        {
            if (!isActiveAndEnabled || _body == null || IsDashing ||
                direction.sqrMagnitude <= 0f || distance <= 0f || duration <= 0f)
                return false;

            _dashVelocity = direction.normalized * (distance / duration);
            _dashRemaining = duration;
            DashStarted?.Invoke();
            return true;
        }

        public void CancelDash()
        {
            if (!IsDashing)
                return;

            _dashRemaining = 0f;
            _dashVelocity = Vector2.zero;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
            DashFinished?.Invoke();
        }

        public void ApplyKnockback(Vector2 velocity)
        {
            if (_body == null || velocity.sqrMagnitude <= 0f)
                return;
            CancelDash();
            _knockbackVelocity = velocity;
            _knockbackRemaining = _knockbackDuration;
        }

        private void FixedUpdate()
        {
            if (_body == null)
                return;

            if (_knockbackRemaining > 0f)
            {
                _body.linearVelocity = _knockbackVelocity;
                _knockbackRemaining = Mathf.Max(0f, _knockbackRemaining - Time.fixedDeltaTime);
                if (_knockbackRemaining <= 0f)
                    _knockbackVelocity = Vector2.zero;
                return;
            }

            if (IsDashing)
            {
                // Scale the final physics step to preserve the configured dash distance.
                float step = Mathf.Min(Time.fixedDeltaTime, _dashRemaining);
                _body.linearVelocity = _dashVelocity * (step / Time.fixedDeltaTime);
                _dashRemaining = Mathf.Max(0f, _dashRemaining - step);
                if (!IsDashing)
                {
                    _dashVelocity = Vector2.zero;
                    DashFinished?.Invoke();
                }
                return;
            }

            _body.linearVelocity = _moveDirection * _moveSpeed;
        }

        private void OnDisable()
        {
            CancelDash();
            _moveDirection = Vector2.zero;
            if (_body != null)
                _body.linearVelocity = Vector2.zero;
        }
    }
}
