using System;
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
        [SerializeField, Range(0f, 1f)] private float _attackHitNormalizedTime = 0.4f;
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;
        [SerializeField] private GameEventChannelSO _eventChannel;

        private TextMesh _textMesh;
        private MeshRenderer _textRenderer;
        private Font _runtimeFont;
        private TextWeaponDamageModule _damage;
        private Vector3 _gripOffset;
        private Quaternion _restLocalRotation;
        private readonly MeleeComboSequence _combo = new MeleeComboSequence();
        private AgentTrigger _attackEvents;
        private bool _damageCastPerformed;
        private bool _hitEventKnown;
        private bool _usesHitEvent;
        private bool _initialized;

        public string CurrentText { get; private set; } = string.Empty;
        public bool IsAttacking => _combo.IsAttacking;
        public int CurrentComboStep => _combo.CurrentStep + 1;
        public bool IsComboWindowOpen => _combo.IsComboWindowOpen;
        public event Action<string> TextChanged;
        public event Action<int> ComboAttackStarted;

        public void Initialize(ModuleOwner owner)
        {
            if (_initialized)
                return;
            _initialized = true;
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
                _combo.OpenComboWindow();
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
            if (CurrentText == value)
                return;
            CancelAttack();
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
            _damageCastPerformed = false;
            _hitEventKnown = false;
            _usesHitEvent = false;
            _damage.BeginAttack();
            ComboAttackStarted?.Invoke(step + 1);
            return true;
        }

        private bool CanAttack()
        {
            return _initialized && isActiveAndEnabled && CurrentText.Length > 0 &&
                _renderer != null && _renderer.isActiveAndEnabled && _comboAttacks.Length > 0;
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
            if (_renderer.TryGetAnimationProgress(out float progress, out bool hasHitEvent))
            {
                _hitEventKnown = true;
                _usesHitEvent = hasHitEvent && _attackEvents != null;
                if (!_usesHitEvent && progress >= _attackHitNormalizedTime)
                    CastAttackDamage();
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
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (!IsAttacking)
                return;
            if (completed && CanAttack() && !_damageCastPerformed && (!_hitEventKnown || !_usesHitEvent))
                CastAttackDamage();
            _damage.CancelAttack();
            _combo.Reset();
            transform.localRotation = _restLocalRotation;
        }

        private void CastAttackDamage()
        {
            if (!IsAttacking || _damageCastPerformed || !CanAttack() || Time.timeScale <= 0f)
                return;
            _damageCastPerformed = true;
            _damage.Cast(_textRenderer);
        }

        public void CancelAttack()
        {
            bool wasAttacking = IsAttacking;
            _combo.Reset();
            _damage?.CancelAttack();
            _damageCastPerformed = false;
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
