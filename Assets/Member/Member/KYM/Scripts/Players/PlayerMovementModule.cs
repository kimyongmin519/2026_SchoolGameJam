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

        public void Initialize(ModuleOwner owner)
        {
            _ownerTransform = owner.transform;
        }

        public void SetMoveInput(Vector2 input)
        {
            // Keep diagonal movement at the same speed as horizontal/vertical movement.
            _moveDirection = Vector2.ClampMagnitude(input, 1f);
        }

        private void Update()
        {
            if (_ownerTransform == null)
                return;

            Vector3 displacement = new Vector3(_moveDirection.x, _moveDirection.y, 0f);
            _ownerTransform.position += displacement * (_moveSpeed * Time.deltaTime);
        }

        private void OnDisable()
        {
            _moveDirection = Vector2.zero;
        }
    }
}
