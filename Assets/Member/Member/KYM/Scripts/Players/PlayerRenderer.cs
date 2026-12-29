using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using GGMLib.ModuleSystems;
using KYM.Enemies.Bosses;
using Member.Member.KYM.Scripts.Agents;
using UnityEngine;
using PCM.UI;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class PlayerRenderer : MonoBehaviour, IModule
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private string _idleStateName = "Base Layer.Idle";
        [Tooltip("Resting hand sprites to hide while a weapon replaces them with rush punches.")]
        [SerializeField] private SpriteRenderer[] _handRenderers = System.Array.Empty<SpriteRenderer>();
        [Tooltip("Angle correction for the sprite's forward direction: up = -90, right = 0.")]
        [SerializeField] private float _angleOffset = -90f;
        [SerializeField, Min(0.02f)] private float _hitBlinkInterval = 0.08f;
        [SerializeField] private Material _deathFragmentMaterial;
        private SpriteRenderer _bodySprite;
        private bool _isBlinking;
        private bool _bodyHiddenBeforeBlink;
        private float _blinkStartedAt;
        private float _blinkUntil;

        public void BeginHitBlink(float duration)
        {
            if (!isActiveAndEnabled || duration <= 0f)
                return;
            if (_bodySprite == null)
                _bodySprite = GetComponent<SpriteRenderer>();
            if (_bodySprite == null)
                return;
            if (!_isBlinking)
                _bodyHiddenBeforeBlink = _bodySprite.forceRenderingOff;
            _isBlinking = true;
            _blinkStartedAt = Time.time;
            _blinkUntil = Time.time + duration;
            UpdateHitBlink();
        }

        public void StopHitBlink()
        {
            if (_isBlinking && _bodySprite != null)
                _bodySprite.forceRenderingOff = _bodyHiddenBeforeBlink;
            _isBlinking = false;
        }

        private void UpdateHitBlink()
        {
            if (!_isBlinking)
                return;
            if (Time.time >= _blinkUntil || _bodySprite == null)
            {
                StopHitBlink();
                return;
            }
            bool hidden = Mathf.FloorToInt((Time.time - _blinkStartedAt) / Mathf.Max(0.02f, _hitBlinkInterval)) % 2 == 0;
            _bodySprite.forceRenderingOff = _bodyHiddenBeforeBlink || hidden;
        }

        private Vector2 _pointerScreenPosition;
        private bool _hasTarget;
        private int _playingStateHash;
        private int _playingLayer;
        private int _requestedFrame;
        private bool _waitingForAnimation;
        private RuntimeAnimatorController _playingController;
        private bool[] _handVisibilityBeforeRush;
        private bool _handsHidden;
        private AgentTrigger _agentTrigger;
        private readonly List<AnimatorClipInfo> _clipInfos = new List<AnimatorClipInfo>();
        private bool _checkedHitEvent;
        private bool _hasHitEvent;
        private bool _hasTimedClip;
        private AnimParamSO _weaponIdleAnimation;
        private bool _holdAnimationEnd;

        public bool IsPlayingAnimation { get; private set; }
        public Vector2 FacingDirection
        {
            get
            {
                float angle = (transform.eulerAngles.z - _angleOffset) * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }
        public bool HasWeaponIdleAnimation => _weaponIdleAnimation != null && _animator != null &&
            _animator.runtimeAnimatorController != null && !string.IsNullOrWhiteSpace(_weaponIdleAnimation.ParamName) &&
            _animator.HasState(0, Animator.StringToHash(_weaponIdleAnimation.ParamName));
        public event Action<bool> AnimationPlaybackFinished;

        public void Initialize(ModuleOwner owner)
        {
            UnsubscribeAnimationEvents();
            _agentTrigger = owner.GetModule<AgentTrigger>();
            if (_animator == null)
                _animator = GetComponent<Animator>();

            if (_worldCamera == null)
                _worldCamera = Camera.main;
            if (isActiveAndEnabled)
                SubscribeAnimationEvents();
        }

        private void OnEnable()
        {
            SubscribeAnimationEvents();
            PlayIdleAnimation();
        }

        private void SubscribeAnimationEvents()
        {
            if (_agentTrigger == null)
                return;
            _agentTrigger.OnAnimationEndEvent -= HandleAnimationEnd;
            _agentTrigger.OnAnimationEndEvent += HandleAnimationEnd;
        }

        private void UnsubscribeAnimationEvents()
        {
            if (_agentTrigger != null)
                _agentTrigger.OnAnimationEndEvent -= HandleAnimationEnd;
        }

        private void HandleAnimationEnd()
        {
            if (!_waitingForAnimation)
                FinishPlayback(true);
        }

        public bool TryPlayAnimation(AnimParamSO animation, int layerIndex = 0)
        {
            if (animation == null)
            {
                Debug.LogWarning("Assign a named AnimParamSO to every combo attack.", this);
                return false;
            }
            return TryPlayAnimation(animation.ParamName, layerIndex);
        }

        public void CancelAnimationPlayback()
        {
            FinishPlayback(false);
        }

        public bool TryPlayHeldAnimation(AnimParamSO animation, int layerIndex = 0)
        {
            if (!TryPlayAnimation(animation, layerIndex))
                return false;
            _holdAnimationEnd = true;
            return true;
        }

        public void CompleteAnimationPlayback()
        {
            if (!IsPlayingAnimation)
                return;
            FinishPlayback(true);
        }

        public void SetIdleAnimation(AnimParamSO animation)
        {
            bool changed = _weaponIdleAnimation != animation;
            _weaponIdleAnimation = animation;
            if (changed && animation != null && _animator != null &&
                _animator.runtimeAnimatorController != null && !HasWeaponIdleAnimation)
                Debug.LogWarning($"Weapon idle state '{animation.ParamName}' was not found on layer 0. Using the default Idle.", this);
            PlayIdleAnimation();
        }

        private void PlayIdleAnimation()
        {
            if (!isActiveAndEnabled || IsPlayingAnimation || _handsHidden || _animator == null ||
                !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null)
                return;

            string stateName = HasWeaponIdleAnimation ? _weaponIdleAnimation.ParamName : _idleStateName;
            if (string.IsNullOrWhiteSpace(stateName))
                return;
            int stateHash = Animator.StringToHash(stateName);
            if (!_animator.HasState(0, stateHash))
                return;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash == stateHash || state.shortNameHash == stateHash)
                return;
            if (_animator.IsInTransition(0))
            {
                AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
                if (next.fullPathHash == stateHash || next.shortNameHash == stateHash)
                    return;
            }
            // Idle is a freely looping pose, not an attack playback lock.
            _animator.Play(stateHash, 0, 0f);
        }

        private void FinishPlayback(bool completed)
        {
            if (!IsPlayingAnimation)
                return;
            _waitingForAnimation = false;
            IsPlayingAnimation = false;
            PlayIdleAnimation();
            AnimationPlaybackFinished?.Invoke(completed);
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

        public Vector2 GetAimDirection(Vector2 screenPosition)
        {
            if (_worldCamera == null)
                _worldCamera = Camera.main;
            if (_worldCamera == null)
                return FacingDirection;
            Ray ray = _worldCamera.ScreenPointToRay(screenPosition);
            var plane = new Plane(Vector3.forward, transform.position);
            if (!plane.Raycast(ray, out float distance))
                return FacingDirection;
            Vector2 direction = ray.GetPoint(distance) - transform.position;
            return direction.sqrMagnitude > 0.000001f ? direction.normalized : FacingDirection;
        }

        public void SetHandsHidden(bool hidden)
        {
            if (_handsHidden == hidden)
                return;

            if (hidden)
            {
                if (_handVisibilityBeforeRush == null || _handVisibilityBeforeRush.Length != _handRenderers.Length)
                    _handVisibilityBeforeRush = new bool[_handRenderers.Length];
                for (int i = 0; i < _handRenderers.Length; i++)
                {
                    if (_handRenderers[i] == null)
                        continue;
                    _handVisibilityBeforeRush[i] = _handRenderers[i].forceRenderingOff;
                    _handRenderers[i].forceRenderingOff = true;
                }
            }
            else
            {
                for (int i = 0; i < _handRenderers.Length && i < _handVisibilityBeforeRush.Length; i++)
                {
                    if (_handRenderers[i] != null)
                        _handRenderers[i].forceRenderingOff = _handVisibilityBeforeRush[i];
                }
            }
            _handsHidden = hidden;
            if (!hidden)
                PlayIdleAnimation();
        }

        public bool TryPlayAnimation(string stateName, int layerIndex = 0)
        {
            return TryPlayAnimation(stateName, layerIndex, false);
        }

        // The caller owns the combo window. Replace playback without an idle pose or end callback.
        public bool TryContinueAnimation(AnimParamSO animation, int layerIndex = 0)
        {
            return animation != null && IsPlayingAnimation &&
                TryPlayAnimation(animation.ParamName, layerIndex, true);
        }

        private bool TryPlayAnimation(string stateName, int layerIndex, bool replaceCurrent)
        {
            if (!isActiveAndEnabled || (IsPlayingAnimation && !replaceCurrent))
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
            // Play is evaluated later by Animator. Lock now to reject requests in this frame.
            _playingStateHash = stateHash;
            _playingLayer = layerIndex;
            _playingController = _animator.runtimeAnimatorController;
            _requestedFrame = Time.frameCount;
            _waitingForAnimation = true;
            _checkedHitEvent = false;
            _holdAnimationEnd = false;
            IsPlayingAnimation = true;
            return true;
        }

        public bool TryGetAnimationProgress(out float progress, out bool hasHitEvent)
        {
            progress = 0f;
            hasHitEvent = false;
            if (!IsPlayingAnimation || _waitingForAnimation || _animator == null ||
                !_animator.isActiveAndEnabled || _animator.runtimeAnimatorController != _playingController ||
                _playingLayer >= _animator.layerCount)
                return false;
            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(_playingLayer);
            if (!IsPlayingState(state))
                return false;

            if (!_checkedHitEvent)
            {
                _hasHitEvent = false;
                _hasTimedClip = false;
                _clipInfos.Clear();
                _animator.GetCurrentAnimatorClipInfo(_playingLayer, _clipInfos);
                foreach (AnimatorClipInfo info in _clipInfos)
                {
                    if (info.clip == null)
                        continue;
                    _hasTimedClip |= info.clip.length > 0.0001f;
                    foreach (AnimationEvent animationEvent in info.clip.events)
                    {
                        if (animationEvent.functionName == nameof(AgentTrigger.AttackEventTrigger))
                        {
                            _hasHitEvent = true;
                            break;
                        }
                    }
                }
                _checkedHitEvent = true;
            }
            progress = _hasTimedClip ? state.normalizedTime : 1f;
            hasHitEvent = _hasHitEvent;
            return true;
        }

        private void UpdateAnimationPlayback()
        {
            if (!IsPlayingAnimation)
                return;

            if (_animator == null || !_animator.isActiveAndEnabled ||
                _animator.runtimeAnimatorController != _playingController ||
                _playingLayer >= _animator.layerCount)
            {
                FinishPlayback(false);
                return;
            }

            bool transitioning = _animator.IsInTransition(_playingLayer);
            if (transitioning && IsPlayingState(_animator.GetNextAnimatorStateInfo(_playingLayer)))
            {
                _waitingForAnimation = false;
                return;
            }

            AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(_playingLayer);
            if (IsPlayingState(state))
            {
                // A repeated state may still report its previous completed playback before Play is evaluated.
                if (_waitingForAnimation && Time.frameCount == _requestedFrame && state.normalizedTime >= 1f)
                    return;

                _waitingForAnimation = false;
                if (!state.loop && state.normalizedTime >= 1f && !_holdAnimationEnd)
                    FinishPlayback(true);
                return;
            }

            // Give a newly requested state this frame to enter. Leaving it also cancels the lock.
            if (!_waitingForAnimation || Time.frameCount != _requestedFrame)
                FinishPlayback(false);
        }

        private bool IsPlayingState(AnimatorStateInfo state)
        {
            return state.fullPathHash == _playingStateHash || state.shortNameHash == _playingStateHash;
        }

        private void LateUpdate()
        {
            UpdateHitBlink();
            UpdateAnimationPlayback();
            PlayIdleAnimation();
            if (!_hasTarget || PauseMenu.IsOpen)
                return;

            if (_worldCamera == null)
                _worldCamera = Camera.main;

            if (_worldCamera == null)
                return;

            // Recalculate even with a stationary mouse, since the player/camera can move.
            Ray pointerRay = _worldCamera.ScreenPointToRay(_pointerScreenPosition);
            Plane playerPlane = new Plane(Vector3.forward, transform.position);
            if (!playerPlane.Raycast(pointerRay, out float distance))
                return;

            Vector2 direction = pointerRay.GetPoint(distance) - transform.position;
            if (direction.sqrMagnitude < 0.000001f)
                return;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle + _angleOffset);
        }

        public void PlayDeath()
        {
            // Finish playback and restore blinking/hand visibility before taking the sprites apart.
            enabled = false;
            foreach (Animator animator in GetComponentsInChildren<Animator>(true))
                animator.enabled = false;

            if (_bodySprite == null)
                _bodySprite = GetComponent<SpriteRenderer>();
            ShatterSprite(_bodySprite);
            foreach (SpriteRenderer hand in _handRenderers)
                ShatterSprite(hand);
        }

        private void ShatterSprite(SpriteRenderer source)
        {
            if (source == null || !source.gameObject.activeInHierarchy || !source.enabled)
                return;

            var outline = source.GetComponent<KYM.Graphics.SpritePixelOutline>();
            if (outline != null)
                outline.enabled = false;
            if (_deathFragmentMaterial == null || source.sprite == null)
            {
                source.enabled = false;
                return;
            }

            var shatter = source.GetComponent<BossSpriteShatter>();
            if (shatter == null)
                shatter = source.gameObject.AddComponent<BossSpriteShatter>();
            shatter.Play(source, _deathFragmentMaterial);
        }

        private void OnDisable()
        {
            StopHitBlink();
            UnsubscribeAnimationEvents();
            FinishPlayback(false);
            SetHandsHidden(false);
            ClearTarget();
        }
    }
}
