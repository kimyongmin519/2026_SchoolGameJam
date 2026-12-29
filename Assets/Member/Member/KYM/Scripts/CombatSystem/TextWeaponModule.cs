using System;
using System.Collections.Generic;
using GGMLib.AnimateSystem;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.SoundSystem;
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
        [Header("Test Weapon")]
        [Tooltip("테스트용: 실행당 한 번, 인벤토리가 비어 있을 때 기본 단어를 지급합니다.")]
        [SerializeField] private bool _grantTestWord;
        [SerializeField] private string _testWord = "김용민";
        [Header("Text Visual")]
        [SerializeField] private Font _font;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private Shader _chargeShader;
        [SerializeField] private Color _chargeColor = new Color(0.05f, 0.2f, 0.85f, 1f);
        [SerializeField] private Vector3 _textRotation = new Vector3(0f, 0f, 90f);
        [SerializeField, Min(0.05f)] private float _letterHeight = 0.45f;
        [SerializeField, Min(0.1f)] private float _maxLength = 3f;
        [SerializeField] private AnimParamSO[] _comboAttacks = Array.Empty<AnimParamSO>();
        [SerializeField] private AnimParamSO _armedIdleAnimation;
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;
        [SerializeField] private GameEventChannelSO _eventChannel;
        [Header("Word Throw")]
        [SerializeField, Min(0.1f)] private float _throwSpeed = 18f;
        [SerializeField, Min(0.1f)] private float _pickupRadius = 1f;
        [SerializeField, Min(0.1f)] private float _throwMaxDistance = 30f;
        [SerializeField] private LayerMask _wallLayers = 1 << 3;
        [SerializeField, Min(0.05f)] private float _embeddedTickInterval = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _embeddedTickDamageMultiplier = 0.2f;
        [Header("Unarmed Weapon")]
        [SerializeField] private AnimParamSO[] _fistAttacks = Array.Empty<AnimParamSO>();
        [SerializeField, Min(0.1f)] private float _fistReach = 0.8f;
        [SerializeField] private Vector2 _fistHitSize = new Vector2(0.65f, 0.65f);
        [SerializeField, Min(0f)] private float _fistDamageMultiplier = 0.6f;
        [Header("Charged Melee")]
        [SerializeField, Min(0.05f)] private float _meleeHoldThreshold = 0.25f;
        [SerializeField] private AnimParamSO _meleeChargeAnimation;
        [SerializeField] private AnimParamSO _chargedMeleeAnimation;
        [SerializeField, Min(0.05f)] private float _meleeChargeDuration = 0.25f;
        [SerializeField, Min(1f)] private float _chargedMeleeDamageMultiplier = 2f;

        private TextMesh _textMesh;
        private MeshRenderer _textRenderer;
        private Font _runtimeFont;
        private Material _textMaterial;
        private MaterialPropertyBlock _textProperties;
        private static readonly int ChargeProgressId = Shader.PropertyToID("_ChargeProgress");
        private static readonly int ChargeColorId = Shader.PropertyToID("_ChargeColor");
        private static readonly int TextMinXId = Shader.PropertyToID("_TextMinX");
        private static readonly int TextWidthId = Shader.PropertyToID("_TextWidth");
        private TextWeaponDamageModule _damage;
        private Vector3 _gripOffset;
        private Quaternion _restLocalRotation;
        private readonly MeleeComboSequence _combo = new MeleeComboSequence();
        private AgentTrigger _attackEvents;
        private bool _initialized;
        private Transform _ownerRoot;
        private WordWeaponInventory Inventory => WordWeaponSession.Inventory;
        internal float? CurrentPower => Inventory.CurrentPower;
        private readonly List<ThrownWord> _thrownWords = new List<ThrownWord>();
        private int _nextFist;
        private int _activeFist;
        private float _meleeChargeStartedAt;
        private bool _chargedSwing;
        private bool _meleeHeld;
        private int _chargeComboStep = -1;
        public bool HasMeleeInput => _meleeHeld;

        public bool IsChargingMelee { get; private set; }
        public bool IsChargedMeleeAttack => IsAttacking && _chargedSwing;
        public float MeleeChargeNormalized
        {
            get
            {
                if (!IsChargingMelee || !_renderer.TryGetAnimationProgress(out float progress, out _))
                    return 0f;
                return Mathf.Min(Mathf.Clamp01(progress),
                    Mathf.Clamp01((Time.time - _meleeChargeStartedAt) / _meleeChargeDuration));
            }
        }

        [Header("사운드")]
        [SerializeField] private GameEventChannelSO soundChannel;
        [Tooltip("일반 단어 공격을 휘두를 때 재생합니다.")]
        [SerializeField] private SoundClipSO swingSound;
        [Tooltip("차징 애니메이션이 시작될 때 한 번 재생합니다. Loop를 끈 효과음을 사용합니다.")]
        [SerializeField] private SoundClipSO _chargeSound;
        [Tooltip("차징 완료 후 공격을 휘두를 때 재생합니다.")]
        [SerializeField] private SoundClipSO _chargedSwingSound;
        [Tooltip("단어 근접 공격이 적중할 때 재생합니다.")]
        [SerializeField] private SoundClipSO slapSound;
        [SerializeField] private SoundClipSO _fistSwingSound;
        [SerializeField] private SoundClipSO _fistHitSound;
        [SerializeField] private SoundClipSO _throwSound;
        [SerializeField] private SoundClipSO _thrownBossHitSound;
        [SerializeField] private SoundClipSO _thrownWallHitSound;
        [Tooltip("투사체 반사 성공 시 공격당 한 번 재생합니다.")]
        [SerializeField] private SoundClipSO _projectileReflectSound;

        private void PlaySound(SoundClipSO clip)
        {
            if (soundChannel != null && clip != null)
                soundChannel.RaiseEvent(new PlaySoundEvent().Init(transform.position, clip));
        }

        private void HandleProjectileReflected()
        {
            PlaySound(_projectileReflectSound);
        }

        public bool TryBeginMeleeCharge()
        {
            if (!CanAttack() || Time.timeScale <= 0f || _meleeHeld)
                return false;
            _meleeChargeStartedAt = Time.time;
            _meleeHeld = true;
            return true;
        }

        public bool EnsureMeleeCharge()
        {
            if (!_meleeHeld)
                return TryBeginMeleeCharge();
            if (IsChargingMelee && _renderer.IsPlayingAnimation)
                return true;
            // Confirm a hold before interrupting an existing combo swing.
            if (Time.time - _meleeChargeStartedAt < _meleeHoldThreshold)
                return true;
            return Time.timeScale > 0f && StartMeleeChargeAnimation();
        }

        private bool StartMeleeChargeAnimation()
        {
            if (!CanAttack())
                return false;
            float startedAt = _meleeChargeStartedAt;
            int comboStep = IsComboWindowOpen && !_chargedSwing ? _combo.CurrentStep : -1;
            // Clear the previous damage window and animation lock before entering charge.
            CancelAttack();
            if (_renderer.IsPlayingAnimation)
                _renderer.CancelAnimationPlayback();
            _meleeHeld = true;
            _meleeChargeStartedAt = startedAt;
            _chargeComboStep = comboStep;
            _restLocalRotation = transform.localRotation;
            if (!_renderer.TryPlayHeldAnimation(_meleeChargeAnimation, _animationLayer))
                return false;
            IsChargingMelee = true;
            PlaySound(_chargeSound);
            return true;
        }

        public bool ReleaseMeleeCharge()
        {
            if (!_meleeHeld)
                return false;
            if (Time.timeScale <= 0f)
            {
                CancelAttack();
                return false;
            }
            if (!IsChargingMelee)
            {
                _meleeHeld = false;
                return TryAttack();
            }
            if (MeleeChargeNormalized < 1f)
            {
                // Release the held animation lock before requesting a normal swing.
                int previousComboStep = _chargeComboStep;
                CancelAttack();
                _combo.Configure(_comboAttacks.Length);
                _combo.RestoreComboWindow(previousComboStep);
                return TryAttack();
            }
            _meleeHeld = false;
            IsChargingMelee = false;
            _combo.Configure(1);
            if (!_combo.TryRequest(out _) ||
                !_renderer.TryContinueAnimation(_chargedMeleeAnimation, _animationLayer))
            {
                CancelAttack();
                // Playback still belongs to the charge if starting the swing failed.
                _renderer.CancelAnimationPlayback();
                return false;
            }
            _chargedSwing = true;
            _damage.BeginAttack();
            PlaySound(_chargedSwingSound);
            ComboAttackStarted?.Invoke(1);
            return true;
        }

        public string CurrentText { get; private set; } = string.Empty;
        public bool IsAttacking => _combo.IsAttacking;
        public int CurrentComboStep => _combo.CurrentStep + 1;
        public bool IsComboWindowOpen => _combo.IsComboWindowOpen;
        public IReadOnlyList<string> Words => Inventory.Words;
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
            if (_grantTestWord)
                WordWeaponSession.GrantTestWordIfEmpty(_testWord);
            HandleInventoryChanged();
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
            Inventory.Changed -= HandleInventoryChanged;
            Inventory.Changed += HandleInventoryChanged;
            if (_initialized)
                HandleInventoryChanged();
            SubscribeAnimationEvents();
            if (_eventChannel != null)
                _eventChannel.AddListener<TextWeaponRequestedEvent>(HandleRequest);
        }

        private void SubscribeAnimationEvents()
        {
            UnsubscribeAnimationEvents();
            if (_damage != null)
                _damage.ProjectileReflected += HandleProjectileReflected;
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
            if (_damage != null)
                _damage.ProjectileReflected -= HandleProjectileReflected;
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
            _textMesh.text = string.Empty;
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
            _textRenderer.enabled = false;
            _textRenderer.sharedMaterial = _font.material;
            _textRenderer.sortingOrder = 5;
            Shader shader = _chargeShader != null ? _chargeShader : Shader.Find("KYM/Word Charge");
            if (shader != null)
            {
                _textMaterial = new Material(shader) { name = "Word Charge Material" };
                _textMaterial.mainTexture = _font.material.mainTexture;
                _textRenderer.sharedMaterial = _textMaterial;
                _textProperties = new MaterialPropertyBlock();
                Font.textureRebuilt += HandleFontTextureRebuilt;
            }
        }

        private void HandleFontTextureRebuilt(Font font)
        {
            if (font == _font && _textMaterial != null)
                _textMaterial.mainTexture = font.material.mainTexture;
        }

        private void UpdateChargeVisual()
        {
            if (_textMaterial == null || _textRenderer == null)
                return;
            Bounds bounds = _textRenderer.localBounds;
            _textRenderer.GetPropertyBlock(_textProperties);
            _textProperties.SetFloat(ChargeProgressId, MeleeChargeNormalized);
            _textProperties.SetColor(ChargeColorId, _chargeColor);
            _textProperties.SetFloat(TextMinXId, bounds.min.x);
            _textProperties.SetFloat(TextWidthId, Mathf.Max(0.0001f, bounds.size.x));
            _textRenderer.SetPropertyBlock(_textProperties);
        }

        // Connect UnityEvent<string> or another injection source here.
        public void SetText(string text) => AcquireWord(text, null);

        internal void AcquireWord(string text, float? power)
        {
            if (!_initialized)
                Initialize(GetComponentInParent<ModuleOwner>());
            Inventory.Acquire(text, power);
            if (!isActiveAndEnabled)
                HandleInventoryChanged();
        }

        private void HandleInventoryChanged()
        {
            if (!_initialized || _textMesh == null)
                return;
            _damage.WordPower = CurrentPower;
            // Set the return pose before canceling an attack or finishing a throw.
            if (_renderer != null)
                _renderer.SetIdleAnimation(Inventory.Words.Count > 0 ? _armedIdleAnimation : null);
            EquipText(Inventory.Current);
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
            if (!CanAttack() || Time.timeScale <= 0f || (IsAttacking && _chargedSwing) ||
                (_renderer.IsPlayingAnimation && !IsAttacking))
                return false;
            if (IsUnarmed)
                return TryFistAttack();
            _combo.Configure(_comboAttacks.Length);
            bool continuing = IsAttacking && _renderer.IsPlayingAnimation;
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
            PlaySound(swingSound);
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
            PlaySound(_fistSwingSound);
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
                _throwSpeed * speedMultiplier, _pickupRadius, _throwMaxDistance, _wallLayers, damageMultiplier,
                _embeddedTickInterval, _embeddedTickDamageMultiplier,
                soundChannel, _thrownBossHitSound, _thrownWallHitSound);
            _thrownWords.RemoveAll(word => word == null);
            _thrownWords.Add(projectile);
            Inventory.TryRemoveCurrent(out _);
            PlaySound(_throwSound);
            return true;
        }

        private void Update()
        {
            if (!CanAttack())
            {
                CancelAttack();
                return;
            }
            if (Time.timeScale <= 0f)
                return;
            if (!IsAttacking)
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
            UpdateChargeVisual();
            // Query after animation, aiming, and text scale correction have updated the visible weapon.
            CastAttackDamage();
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (IsChargingMelee)
                _meleeHeld = false;
            IsChargingMelee = false;
            _chargedSwing = false;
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
                if (_chargedSwing)
                    _damage.ReflectProjectiles(center, _fistHitSize,
                        Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, direction);
                int hits = _damage.Cast(center, _fistHitSize,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg,
                    _fistDamageMultiplier * (_chargedSwing ? _chargedMeleeDamageMultiplier : 1f));
                if (hits > 0)
                    PlaySound(_fistHitSound);
            }
            else
            {
                if (_chargedSwing)
                    _damage.ReflectProjectiles(_textRenderer, _renderer.FacingDirection);
                int hits = _damage.Cast(_textRenderer, _chargedSwing ? _chargedMeleeDamageMultiplier : 1f);
                if (hits > 0)
                    PlaySound(slapSound);
            }
        }

        public void CancelAttack()
        {
            bool wasAttacking = IsAttacking;
            bool wasCharging = IsChargingMelee;
            _chargeComboStep = -1;
            _meleeHeld = false;
            IsChargingMelee = false;
            _chargedSwing = false;
            _combo.Reset();
            _damage?.CancelAttack();
            if ((wasAttacking || wasCharging) && _renderer != null)
                _renderer.CancelAnimationPlayback();
            if (wasAttacking)
                transform.localRotation = _restLocalRotation;
            UpdateChargeVisual();
        }

        private void OnDisable()
        {
            Inventory.Changed -= HandleInventoryChanged;
            CancelAttack();
            UnsubscribeAnimationEvents();
            if (_eventChannel != null)
                _eventChannel.RemoveListener<TextWeaponRequestedEvent>(HandleRequest);
        }

        private void OnDestroy()
        {
            Font.textureRebuilt -= HandleFontTextureRebuilt;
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
            if (_textMaterial != null)
            {
                if (Application.isPlaying)
                    Destroy(_textMaterial);
                else
                    DestroyImmediate(_textMaterial);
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
