using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using KYM.Players;
using Member.Member.KYM.Scripts.Agents;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextWeaponDamageModule))]
    public class TextWeaponModule : MonoBehaviour, IModule
    {
        [SerializeField] private string _initialText = "김용민";
        [SerializeField] private Font _font;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private Vector3 _textRotation = new Vector3(0f, 0f, 90f);
        [SerializeField, Min(0.05f)] private float _letterHeight = 0.45f;
        [SerializeField, Min(0.1f)] private float _maxLength = 3f;
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;
        [SerializeField] private GameEventChannelSO _eventChannel;
        [Header("Word Throw")]
        [SerializeField, Min(0.1f)] private float _throwSpeed = 18f;
        [SerializeField, Min(0.1f)] private float _pickupRadius = 1f;
        [SerializeField, Min(0.1f)] private float _throwMaxDistance = 30f;
        [SerializeField] private LayerMask _wallLayers = 1 << 3;
        [Header("Unarmed Weapon")]
        [SerializeField] private AnimParamSO[] _fistAttacks = Array.Empty<AnimParamSO>();
        [SerializeField, Min(0.1f)] private float _fistReach = 0.8f;
        [SerializeField] private Vector2 _fistHitSize = new Vector2(0.65f, 0.65f);
        [SerializeField, Min(0f)] private float _fistDamageMultiplier = 0.6f;

        private TextMesh _textMesh;
        private MeshRenderer _textRenderer;
        private Font _runtimeFont;
        private TextWeaponDamageModule _damage;
        private Vector3 _gripOffset;
        private Quaternion _restLocalRotation;
        private readonly MeleeComboSequence _combo = new MeleeComboSequence();
        private AgentTrigger _attackEvents;
        private bool _initialized;
        private Transform _ownerRoot;
        private readonly WordWeaponInventory _inventory = new WordWeaponInventory();
        private readonly List<ThrownWord> _thrownWords = new List<ThrownWord>();
        private int _nextFist;
        private int _activeFist;

        public string CurrentText { get; private set; } = string.Empty;
        public bool IsAttacking => _combo.IsAttacking;
        public int CurrentComboStep => _combo.CurrentStep + 1;
        public bool IsComboWindowOpen => _combo.IsComboWindowOpen;
        public IReadOnlyList<string> Words => _inventory.Words;
        public bool IsUnarmed => CurrentText.Length == 0;
        public event Action<string> TextChanged;
        public event Action InventoryChanged;
        public event Action<int> ComboAttackStarted;

        public void Initialize(ModuleOwner owner)
        {
            if (_initialized)
                return;
            _initialized = true;
            _ownerRoot = owner != null ? owner.transform : transform.root;
            _damage = GetComponent<TextWeaponDamageModule>();
            _damage.Initialize(owner);
            if (_renderer == null)
                _renderer = GetComponentInParent<PlayerRenderer>();
            if (_renderer != null)
                _attackEvents = _renderer.GetComponent<AgentTrigger>();
            _combo.Configure(_comboAttacks.Length);
            CreateText();
            SetText(_initialText);
            if (isActiveAndEnabled)
                SubscribeAnimationEvents();
        }

        private void Start()
        {
            if (!_initialized)
                Initialize(GetComponentInParent<ModuleOwner>());
        }

        private void OnEnable()
        {
            SubscribeAnimationEvents();
            if (_eventChannel != null)
                _eventChannel.AddListener<TextWeaponRequestedEvent>(HandleRequest);
        }

        private void SubscribeAnimationEvents()
        {
            UnsubscribeAnimationEvents();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished += HandleAnimationFinished;
            if (_attackEvents != null)
            {
                _attackEvents.OnAttackEvent += CastAttackDamage;
                _attackEvents.OnComboWindowOpenEvent += OpenComboWindow;
            }
        }

        private void UnsubscribeAnimationEvents()
        {
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished -= HandleAnimationFinished;
            if (_attackEvents != null)
            {
                _attackEvents.OnAttackEvent -= CastAttackDamage;
                _attackEvents.OnComboWindowOpenEvent -= OpenComboWindow;
            }
        }

        private void OpenComboWindow()
        {
            if (CanAttack() && _renderer.IsPlayingAnimation)
            {
                _combo.OpenComboWindow();
                _damage.CancelAttack();
            }
        }

        private void HandleRequest(TextWeaponRequestedEvent evt)
        {
            if (evt.Weapon == this)
                SetText(evt.Text);
        }

        private void CreateText()
        {
            var visual = new GameObject("Held Text", typeof(TextMesh));
            visual.layer = gameObject.layer;
            visual.transform.SetParent(transform, false);
            visual.transform.localRotation = Quaternion.Euler(_textRotation);
            _textMesh = visual.GetComponent<TextMesh>();
            _textMesh.richText = false;
            _textMesh.anchor = TextAnchor.MiddleLeft;
            _textMesh.fontSize = 64;
            _textMesh.characterSize = 1f;
            _textMesh.color = _color;
            if (_font == null)
            {
                _runtimeFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 64);
                _font = _runtimeFont;
            }
            _textMesh.font = _font;
            _textRenderer = visual.GetComponent<MeshRenderer>();
            _textRenderer.sharedMaterial = _font.material;
            _textRenderer.sortingOrder = 5;
        }

        // Connect UnityEvent<string> or another injection source here.
        public void SetText(string text)
        {
            if (!_initialized)
                Initialize(GetComponentInParent<ModuleOwner>());
            string value = (text ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (value.Length == 0)
                _inventory.Clear();
            else
                _inventory.Acquire(value);
            EquipText(_inventory.Current);
            InventoryChanged?.Invoke();
        }

        private void EquipText(string value)
        {
            // Identical strings are still separate inventory entries.
            CancelAttack();
            if (CurrentText == value)
                return;
            string previous = CurrentText;
            CurrentText = value;
            _textMesh.text = value;
            FitText();
            TextChanged?.Invoke(value);
            if (_eventChannel != null)
                _eventChannel.RaiseEvent(new TextWeaponChangedEvent(this, previous, value));
        }

        private void FitText()
        {
            Transform visual = _textMesh.transform;
            visual.localScale = Vector3.one;
            visual.localPosition = Vector3.zero;
            Bounds bounds = _textRenderer.localBounds;
            float scale = Mathf.Min(_letterHeight / Mathf.Max(0.001f, bounds.size.y),
                _maxLength / Mathf.Max(0.001f, bounds.size.x));
            visual.localScale = Vector3.one * scale;
            // Anchor the first visible glyph at the grip, accounting for font bearing.
            _gripOffset = new Vector3(0.05f - bounds.min.x * scale, -bounds.center.y * scale, 0f);
            visual.localPosition = visual.localRotation * _gripOffset;
            _textRenderer.enabled = CurrentText.Length > 0;
        }

        public bool TryAttack()
        {
            if (!CanAttack() || Time.timeScale <= 0f ||
                (_renderer.IsPlayingAnimation && !IsAttacking))
                return false;
            if (IsUnarmed)
                return TryFistAttack();
            _combo.Configure(_comboAttacks.Length);
            bool continuing = IsAttacking;
            if (!_combo.TryRequest(out int step))
                return false;
            if (!continuing)
                _restLocalRotation = transform.localRotation;
            bool started = continuing
                ? _renderer.TryContinueAnimation(_comboAttacks[step], _animationLayer)
                : _renderer.TryPlayAnimation(_comboAttacks[step], _animationLayer);
            if (!started)
            {
                CancelAttack();
                return false;
            }
            _damage.BeginAttack();
            ComboAttackStarted?.Invoke(step + 1);
            return true;
        }

        private bool CanAttack()
        {
            return _initialized && isActiveAndEnabled &&
                _renderer != null && _renderer.isActiveAndEnabled && (IsUnarmed || _comboAttacks.Length > 0);
        }

        private bool TryFistAttack()
        {
            if (IsAttacking)
                return false;
            _combo.Configure(1);
            if (!_combo.TryRequest(out _))
                return false;
            _restLocalRotation = transform.localRotation;
            _activeFist = _nextFist;
            bool started = _fistAttacks.Length > _activeFist && _fistAttacks[_activeFist] != null
                ? _renderer.TryPlayAnimation(_fistAttacks[_activeFist], _animationLayer)
                : _renderer.TryPlayAnimation(_activeFist == 0 ? "RightPunch" : "LeftPunch", _animationLayer);
            if (!started)
            {
                CancelAttack();
                return false;
            }
            _nextFist = 1 - _activeFist;
            _damage.BeginAttack();
            ComboAttackStarted?.Invoke(_activeFist + 1);
            return true;
        }

        public bool TryThrow(Vector2 direction)
        {
            if (!_initialized || !isActiveAndEnabled || Time.timeScale <= 0f || IsUnarmed ||
                direction.sqrMagnitude < 0.0001f || _renderer == null || !_renderer.isActiveAndEnabled ||
                (_renderer.IsPlayingAnimation && !IsAttacking))
                return false;
            CancelAttack();
            return LaunchWord(direction, 1f, 1f);
        }

        internal bool LaunchWord(Vector2 direction, float damageMultiplier, float speedMultiplier)
        {
            if (!_initialized || !isActiveAndEnabled || Time.timeScale <= 0f || IsUnarmed ||
                direction.sqrMagnitude < 0.0001f || _renderer == null || !_renderer.isActiveAndEnabled)
                return false;
            var projectile = new GameObject("Thrown Word").AddComponent<ThrownWord>();
            projectile.Initialize(this, _ownerRoot, _textMesh, _damage, direction,
                _throwSpeed * speedMultiplier, _pickupRadius, _throwMaxDistance, _wallLayers, damageMultiplier);
            _thrownWords.RemoveAll(word => word == null);
            _thrownWords.Add(projectile);
            _inventory.TryRemoveCurrent(out _);
            EquipText(_inventory.Current);
            InventoryChanged?.Invoke();
            return true;
        }

        private void Update()
        {
            if (!CanAttack())
            {
                CancelAttack();
                return;
            }
            if (Time.timeScale <= 0f || !IsAttacking)
                return;
            if (_renderer.TryGetAnimationProgress(out float progress, out _))
            {
                if (progress >= 1f && IsAttacking)
                    _renderer.CompleteAnimationPlayback();
            }
        }

        private void LateUpdate()
        {
            if (!_initialized)
                return;
            // Keep letter size independent of the hand sprite's scale.
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                1f / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
            _textMesh.transform.localRotation = Quaternion.Euler(_textRotation);
            _textMesh.transform.localPosition = _textMesh.transform.localRotation * _gripOffset;
            // Query after animation, aiming, and text scale correction have updated the visible weapon.
            CastAttackDamage();
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (!IsAttacking)
                return;
            _damage.CancelAttack();
            _combo.Reset();
            transform.localRotation = _restLocalRotation;
        }

        private void CastAttackDamage()
        {
            if (!IsAttacking || IsComboWindowOpen || !CanAttack() ||
                !_renderer.IsPlayingAnimation || Time.timeScale <= 0f)
                return;
            if (IsUnarmed)
            {
                // Punch clips have no hit events; use their forward extension as the hit window.
                if (!_renderer.TryGetAnimationProgress(out float progress, out _) ||
                    progress < 0.2f || progress > 0.65f)
                    return;
                Vector2 direction = _renderer.FacingDirection;
                Vector2 center = (Vector2)_ownerRoot.position + direction * _fistReach;
                _damage.Cast(center, _fistHitSize,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, _fistDamageMultiplier);
            }
            else
                _damage.Cast(_textRenderer);
        }

        public void CancelAttack()
        {
            bool wasAttacking = IsAttacking;
            _combo.Reset();
            _damage?.CancelAttack();
            if (wasAttacking && _renderer != null)
                _renderer.CancelAnimationPlayback();
            if (wasAttacking)
                transform.localRotation = _restLocalRotation;
        }

        private void OnDisable()
        {
            CancelAttack();
            UnsubscribeAnimationEvents();
            if (_eventChannel != null)
                _eventChannel.RemoveListener<TextWeaponRequestedEvent>(HandleRequest);
        }

        private void OnDestroy()
        {
            foreach (ThrownWord word in _thrownWords)
            {
                if (word != null)
                {
                    if (Application.isPlaying)
                        Destroy(word.gameObject);
                    else
                        DestroyImmediate(word.gameObject);
                }
            }
            if (_runtimeFont != null)
            {
                if (Application.isPlaying)
                    Destroy(_runtimeFont);
                else
                    DestroyImmediate(_runtimeFont);
            }
        }
    }
}
