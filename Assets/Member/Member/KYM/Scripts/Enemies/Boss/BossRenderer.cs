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
        [SerializeField] private string _stunState = "Base Layer.SpikeBurst";
        [SerializeField] private string _deathState = "Base Layer.SpikeDie";
        [Header("Death Shatter")]
        [SerializeField] private BossSpriteShatter _deathShatter;
        [Header("Phase Two Visuals")]
        [SerializeField] private string _phaseTwoIdleState;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _phaseTwoColor = Color.white;
        [Header("Phase Two Shake")]
        [SerializeField, Min(0f)] private float _phaseShakePosition = 0.025f;
        [SerializeField, Min(0f)] private float _phaseShakeRotation = 1.5f;
        [SerializeField, Min(0.1f)] private float _phaseShakeFrequency = 24f;

        private Tween _punch;
        private Tween _bounce;
        private Transform _bouncePivot;
        private Quaternion _bounceRestRotation;
        private Vector2 _bounceDirection;
        private Vector3 _restScale;
        private int _playingState;
        private bool _isPlaying;
        private bool _playOnce;
        private bool _loopUntilStopped;
        private bool _holdOnFinish;
        private bool _holdingFinalPose;
        private float _animatorSpeed;
        private bool _phaseTwoShaking;
        private float _phaseShakeBlend;
        private Vector3 _phaseRestPosition;
        private Quaternion _phaseRestRotation;
        private bool _phaseTwo;
        private bool _hasOriginalColor;
        private Color _originalColor;
        private float _phaseColorBlend;
        private ModuleOwner _owner;
        private string IdleState => _phaseTwo && !string.IsNullOrWhiteSpace(_phaseTwoIdleState)
            ? _phaseTwoIdleState : _idleState;
        public event Action AnimationFinished;
        public bool IsPlayingAnimation => _isPlaying;
        public bool IsPhaseShakeSuspended { get; set; }

        public void Initialize(ModuleOwner owner)
        {
            _owner = owner;
            if (_deathShatter == null)
                _deathShatter = GetComponent<BossSpriteShatter>();
            if (_animator == null)
                _animator = GetComponent<Animator>();
            CacheOriginalColor();
        }

        public void Play(string stateName, bool playOnce = false) => TryPlay(stateName, playOnce);

        public void SetPhaseTwo(bool phaseTwo)
        {
            _phaseTwo = phaseTwo;
            SetPhaseTwoColorBlend(phaseTwo ? _phaseColorBlend : 0f);
            if (!phaseTwo)
            {
                StopPhaseTwoShake();
                Stop();
            }
        }

        public void SetPhaseTwoColorBlend(float blend)
        {
            CacheOriginalColor();
            _phaseColorBlend = Mathf.Clamp01(blend);
            ApplyPhaseColor();
        }

        private void CacheOriginalColor()
        {
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (_spriteRenderer == null || _hasOriginalColor)
                return;
            _originalColor = _spriteRenderer.color;
            _hasOriginalColor = true;
        }

        private void ApplyPhaseColor()
        {
            if (_spriteRenderer != null && _hasOriginalColor)
                _spriteRenderer.color = Color.Lerp(_originalColor, _phaseTwoColor, _phaseColorBlend);
        }

        public void PlayStun()
        {
            if (TryPlay(_stunState))
                _loopUntilStopped = true;
        }

        public void PlayDeath()
        {
            StopPunch();
            StopBounce();
            StopPhaseTwoShake();
            _loopUntilStopped = false;
            _isPlaying = false;
            Play(_deathState, true);
            _holdOnFinish = true;
            if (!_isPlaying)
                StartDeathShatter();
        }

        private void StartDeathShatter()
        {
            CacheOriginalColor();
            if (_deathShatter == null)
            {
                FinishDeath();
                return;
            }
            _deathShatter.Completed -= FinishDeath;
            _deathShatter.Completed += FinishDeath;
            _deathShatter.Play(_spriteRenderer);
        }

        private void FinishDeath()
        {
            if (_deathShatter != null)
                _deathShatter.Completed -= FinishDeath;
            if (_owner != null)
                Destroy(_owner.gameObject);
        }

        private void CancelDeathShatter()
        {
            if (_deathShatter == null)
                return;
            _deathShatter.Completed -= FinishDeath;
            _deathShatter.Cancel();
        }

        private void RestoreAnimatorSpeed()
        {
            if (!_holdingFinalPose)
                return;
            _holdingFinalPose = false;
            if (_animator != null)
                _animator.speed = _animatorSpeed;
        }

        public void StopStun()
        {
            if (!_loopUntilStopped)
                return;
            _loopUntilStopped = false;
            Play(IdleState);
        }

        public void SetPhaseTwoShake(float blend)
        {
            if (!_phaseTwoShaking)
            {
                _phaseRestPosition = transform.localPosition;
                _phaseRestRotation = transform.localRotation;
            }
            _phaseTwoShaking = true;
            _phaseShakeBlend = Mathf.Clamp01(blend);
        }

        public void StopPhaseTwoShake()
        {
            if (!_phaseTwoShaking)
                return;
            _phaseTwoShaking = false;
            _phaseShakeBlend = 0f;
            transform.localPosition = _phaseRestPosition;
            transform.localRotation = _phaseRestRotation;
        }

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

            RestoreAnimatorSpeed();
            _holdOnFinish = false;
            _playingState = state;
            _playOnce = playOnce;
            _isPlaying = playOnce || state != Animator.StringToHash(IdleState);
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
            CancelDeathShatter();
            RestoreAnimatorSpeed();
            _holdOnFinish = false;
            StopPunch();
            StopBounce();
            _loopUntilStopped = false;
            _isPlaying = false;
            Play(IdleState);
        }

        private void LateUpdate()
        {
            if (_phaseTwo)
                ApplyPhaseColor();
            if (_phaseTwoShaking && !IsPhaseShakeSuspended)
            {
                float time = Time.unscaledTime * _phaseShakeFrequency;
                float strength = Mathf.Lerp(0.2f, 1f, _phaseShakeBlend);
                transform.localPosition = _phaseRestPosition + new Vector3(
                    Mathf.Sin(time * 1.13f), Mathf.Sin(time * 1.71f + 1.2f), 0f) * (_phaseShakePosition * strength);
                transform.localRotation = _phaseRestRotation * Quaternion.Euler(0f, 0f,
                    Mathf.Sin(time * 1.37f + 0.4f) * _phaseShakeRotation * strength);
            }
            if (_bounce != null)
                UpdateBounceOrientation();
            if (!_isPlaying || !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null)
                return;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != _playingState && state.shortNameHash != _playingState)
                return;
            if (_loopUntilStopped && !state.loop && state.normalizedTime >= 1f)
            {
                _animator.Play(_playingState, 0, 0f);
                return;
            }
            if ((!state.loop || _playOnce) && state.normalizedTime >= 1f)
            {
                _isPlaying = false;
                if (_holdOnFinish)
                {
                    _animatorSpeed = _animator.speed;
                    _holdingFinalPose = true;
                    _animator.Play(_playingState, 0, 0.999999f);
                    _animator.speed = 0f;
                    _animator.Update(0f);
                    StartDeathShatter();
                }
                else if (_playingState != Animator.StringToHash(IdleState))
                    Play(IdleState);
                AnimationFinished?.Invoke();
            }
        }

        private void OnDisable()
        {
            CancelDeathShatter();
            RestoreAnimatorSpeed();
            _holdOnFinish = false;
            StopPunch();
            StopBounce();
            _loopUntilStopped = false;
            StopPhaseTwoShake();
            _isPlaying = false;
        }
    }
}
