using Unity.Cinemachine;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineCamera))]
    [AddComponentMenu("KYM/Screen Feedback/Boss Player Camera Follow")]
    public sealed class BossPlayerCameraFollow : CinemachineExtension
    {
        [SerializeField] private Transform _player;
        [SerializeField] private Transform _boss;
        [Tooltip("How much of the midpoint's distance from the original framing to follow.")]
        [SerializeField, Range(0f, 1f)] private float _followStrength = 0.05f;
        [SerializeField, Min(0.01f)] private float _smoothTime = 0.35f;
        [Tooltip("Maximum world-space displacement on each axis, including camera shake.")]
        [SerializeField] private Vector2 _maxOffset = new Vector2(0.25f, 0.25f);

        private Vector3 _anchorPosition;
        private Vector2 _offset;
        private Vector2 _velocity;

        protected override void OnEnable()
        {
            base.OnEnable();
            _anchorPosition = transform.position;
            _offset = Vector2.zero;
            _velocity = Vector2.zero;
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || vcam != ComponentOwner)
                return;

            if (stage == CinemachineCore.Stage.Body)
            {
                UpdateOffset(deltaTime);
                // Apply a correction so Cinemachine never writes the offset into the anchor Transform.
                state.PositionCorrection += new Vector3(_offset.x, _offset.y, 0f);
            }
            else if (stage == CinemachineCore.Stage.Finalize)
            {
                // Noise (including hit feedback) has already run. Bound the combined result.
                Vector3 position = state.GetFinalPosition();
                Vector2 limitedOffset = ClampOffset((Vector2)(position - _anchorPosition));
                state.PositionCorrection += new Vector3(
                    _anchorPosition.x + limitedOffset.x - position.x,
                    _anchorPosition.y + limitedOffset.y - position.y, 0f);
            }
        }

        private void UpdateOffset(float deltaTime)
        {
            if (deltaTime < 0f)
            {
                _offset = Vector2.zero;
                _velocity = Vector2.zero;
                return;
            }

            if (deltaTime == 0f)
                return;

            Vector2 targetOffset = Vector2.zero;
            if (_player != null && _boss != null &&
                _player.gameObject.activeInHierarchy && _boss.gameObject.activeInHierarchy)
            {
                Vector2 midpoint = ((Vector2)_player.position + (Vector2)_boss.position) * 0.5f;
                targetOffset = ClampOffset((midpoint - (Vector2)_anchorPosition) * _followStrength);
            }

            _offset = ClampOffset(Vector2.SmoothDamp(_offset, targetOffset, ref _velocity,
                Mathf.Max(0.01f, _smoothTime), Mathf.Infinity, deltaTime));
        }

        private Vector2 ClampOffset(Vector2 offset)
        {
            float limitX = Mathf.Max(0f, _maxOffset.x);
            float limitY = Mathf.Max(0f, _maxOffset.y);
            return new Vector2(Mathf.Clamp(offset.x, -limitX, limitX),
                Mathf.Clamp(offset.y, -limitY, limitY));
        }
    }
}
