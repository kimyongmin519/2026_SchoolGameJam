using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public class SpriteAnimationEffect : MonoBehaviour
    {
        [Tooltip("Full path to a non-looping Animator state without outgoing transitions.")]
        [SerializeField] private string _stateName = "Base Layer.SwingEffect";
        [SerializeField, Min(0)] private int _layerIndex;

        private Animator _animator;
        private int _stateHash;

        public bool IsPlaying { get; private set; }

        public void Play()
        {
            TryPlay();
        }

        public bool TryPlay()
        {
            if (!enabled || transform.parent == null || !transform.parent.gameObject.activeInHierarchy)
                return false;

            if (_animator == null)
                _animator = GetComponent<Animator>();

            if (!_animator.enabled || _animator.runtimeAnimatorController == null ||
                string.IsNullOrWhiteSpace(_stateName) || _layerIndex < 0)
            {
                Debug.LogWarning("Assign an enabled effect Animator, Controller and valid state/layer.", this);
                Stop();
                return false;
            }

            gameObject.SetActive(true);
            if (!_animator.isInitialized)
                _animator.Rebind();

            _stateHash = Animator.StringToHash(_stateName);
            if (_layerIndex >= _animator.layerCount || !_animator.HasState(_layerIndex, _stateHash))
            {
                Debug.LogWarning($"Effect state '{_stateName}' was not found on layer {_layerIndex}.", this);
                Stop();
                return false;
            }

            _animator.Play(_stateHash, _layerIndex, 0f);
            // Apply the first sprite immediately, including on repeated swings.
            _animator.Update(0f);
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(_layerIndex);
            if (state.loop || state.length <= 0f || _animator.GetCurrentAnimatorClipInfo(_layerIndex).Length == 0)
            {
                Debug.LogWarning("Assign a non-looping animation clip to the effect state.", this);
                Stop();
                return false;
            }

            IsPlaying = true;
            return true;
        }

        private void LateUpdate()
        {
            if (!IsPlaying)
                return;

            if (!_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null ||
                _layerIndex >= _animator.layerCount)
            {
                Stop();
                return;
            }

            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(_layerIndex);
            if (state.fullPathHash != _stateHash || state.normalizedTime >= 1f)
                Stop();
        }

        public void Stop()
        {
            IsPlaying = false;
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            IsPlaying = false;
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }
    }
}
