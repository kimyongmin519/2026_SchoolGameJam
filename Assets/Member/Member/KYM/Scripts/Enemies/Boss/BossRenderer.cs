using System;
using DG.Tweening;
using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class BossRenderer : MonoBehaviour, IModule
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private string _idleState = "Base Layer.SpikeIdle";

        private Tween _punch;
        private Tween _bounce;
        private Transform _bouncePivot;
        private Quaternion _bounceRestRotation;
        private Vector2 _bounceDirection;
        private Vector3 _restScale;
        private int _playingState;
        private bool _isPlaying;
        private bool _playOnce;
        public event Action AnimationFinished;

        public void Initialize(ModuleOwner owner)
        {
            if (_animator == null)
                _animator = GetComponent<Animator>();
        }

        public void Play(string stateName) => TryPlay(stateName);

        public bool TryPlay(string stateName, bool playOnce = false)
        {
            if (_animator == null)
                _animator = GetComponent<Animator>();
            if (!isActiveAndEnabled || !_animator.isActiveAndEnabled ||
                _animator.runtimeAnimatorController == null || string.IsNullOrWhiteSpace(stateName))
                return false;

            int state = Animator.StringToHash(stateName);
            if (!_animator.HasState(0, state))
            {
                Debug.LogWarning($"Boss animation state '{stateName}' was not found on layer 0.", this);
                return false;
            }

            _playingState = state;
            _playOnce = playOnce;
            _isPlaying = playOnce || state != Animator.StringToHash(_idleState);
            _animator.Play(state, 0, 0f);
            return true;
        }

        public void Punch(BossScaleMotionSettings settings)
        {
            if (!isActiveAndEnabled)
                return;
            StopPunch();
            _restScale = transform.localScale;
            Vector3 punch = new Vector3(_restScale.x * settings.Strength, _restScale.y * settings.Strength, 0f);
            _punch = transform.DOPunchScale(punch, Mathf.Max(0.01f, settings.Duration), Mathf.Max(1, settings.Vibrato), settings.Elasticity)
                .SetUpdate(UpdateType.Late)
                .OnComplete(StopPunch);
        }

        public void StopPunch()
        {
            if (_punch == null)
                return;
            Tween punch = _punch;
            _punch = null;
            punch.Kill();
            transform.localScale = _restScale;
        }

        public void Bounce(Vector2 direction, BossScaleMotionSettings settings)
        {
            PlayBounce(direction, settings.Strength, settings.Duration, settings.Vibrato, settings.Elasticity);
        }

        private void PlayBounce(Vector2 direction, float strength, float duration, int vibrato, float elasticity)
        {
            if (!isActiveAndEnabled || direction.sqrMagnitude < 0.0001f)
                return;
            StopBounce();
            if (_bouncePivot == null)
            {
                // Stretch in world space without rotating the sprite or scaling the boss collider.
                _bouncePivot = new GameObject("Bounce Pivot").transform;
                _bouncePivot.SetParent(transform.parent, false);
                _bouncePivot.localPosition = transform.localPosition;
                transform.SetParent(_bouncePivot, false);
                transform.localPosition = Vector3.zero;
            }

            _bounceRestRotation = transform.localRotation;
            _bounceDirection = direction.normalized;
            UpdateBounceOrientation();
            _bounce = _bouncePivot.DOPunchScale(new Vector3(strength, -strength, 0f),
                    Mathf.Max(0.01f, duration), Mathf.Max(1, vibrato), elasticity)
                .SetUpdate(UpdateType.Late)
                .OnComplete(StopBounce);
        }

        private void UpdateBounceOrientation()
        {
            float angle = Mathf.Atan2(_bounceDirection.y, _bounceDirection.x) * Mathf.Rad2Deg;
            _bouncePivot.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localRotation = Quaternion.Inverse(_bouncePivot.localRotation) * _bounceRestRotation;
        }

        public void StopBounce()
        {
            if (_bounce == null)
                return;
            Tween bounce = _bounce;
            _bounce = null;
            bounce.Kill();
            _bouncePivot.localScale = Vector3.one;
            _bouncePivot.localRotation = Quaternion.identity;
            transform.localRotation = _bounceRestRotation;
        }

        public void Stop()
        {
            StopPunch();
            StopBounce();
            _isPlaying = false;
            Play(_idleState);
        }

        private void LateUpdate()
        {
            if (_bounce != null)
                UpdateBounceOrientation();
            if (!_isPlaying || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null)
                return;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != _playingState && state.shortNameHash != _playingState)
                return;
            if ((!state.loop || _playOnce) && state.normalizedTime >= 1f)
            {
                _isPlaying = false;
                if (_playingState != Animator.StringToHash(_idleState))
                    Play(_idleState);
                AnimationFinished?.Invoke();
            }
        }

        private void OnDisable()
        {
            StopPunch();
            StopBounce();
            _isPlaying = false;
        }
    }
}
