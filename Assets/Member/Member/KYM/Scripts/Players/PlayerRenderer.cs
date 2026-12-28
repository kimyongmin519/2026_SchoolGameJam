using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public class PlayerRenderer : MonoBehaviour, IModule
    {
        [SerializeField] private Transform _visual;
        [SerializeField] private Animator _animator;
        [SerializeField] private Camera _worldCamera;
        [Tooltip("Angle correction for the sprite's forward direction: up = -90, right = 0.")]
        [SerializeField] private float _angleOffset = -90f;

        private Vector2 _pointerScreenPosition;
        private bool _hasTarget;

        public void Initialize(ModuleOwner owner)
        {
            if (_visual == null)
                _visual = owner.transform.Find("Visual");

            if (_animator == null && _visual != null)
                _animator = _visual.GetComponent<Animator>();

            if (_worldCamera == null)
                _worldCamera = Camera.main;
        }

        public void SetPointerScreenPosition(Vector2 screenPosition)
        {
            _pointerScreenPosition = screenPosition;
            _hasTarget = true;
        }

        public void ClearTarget()
        {
            _hasTarget = false;
        }

        public bool TryPlayAnimation(string stateName, int layerIndex = 0)
        {
            if (!isActiveAndEnabled)
                return false;

            if (_animator == null || !_animator.isActiveAndEnabled ||
                _animator.runtimeAnimatorController == null)
            {
                Debug.LogWarning("Assign an active Visual Animator with a Controller to PlayerRenderer.", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(stateName) || layerIndex < 0 ||
                layerIndex >= _animator.layerCount)
            {
                Debug.LogWarning("Set a valid animation state name and layer index.", this);
                return false;
            }

            int stateHash = Animator.StringToHash(stateName);
            if (!_animator.HasState(layerIndex, stateHash))
            {
                Debug.LogWarning($"Animation state '{stateName}' was not found on layer {layerIndex}.", this);
                return false;
            }

            _animator.Play(stateHash, layerIndex, 0f);
            return true;
        }

        private void LateUpdate()
        {
            if (!_hasTarget || _visual == null)
                return;

            if (_worldCamera == null)
                _worldCamera = Camera.main;

            if (_worldCamera == null)
                return;

            // Recalculate even with a stationary mouse, since the player/camera can move.
            Ray pointerRay = _worldCamera.ScreenPointToRay(_pointerScreenPosition);
            Plane playerPlane = new Plane(Vector3.forward, _visual.position);
            if (!playerPlane.Raycast(pointerRay, out float distance))
                return;

            Vector2 direction = pointerRay.GetPoint(distance) - _visual.position;
            if (direction.sqrMagnitude < 0.000001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _visual.rotation = Quaternion.Euler(0f, 0f, angle + _angleOffset);
        }

        private void OnDisable()
        {
            ClearTarget();
        }
    }
}
