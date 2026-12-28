using System;
using GGMLib.ModuleSystems;
using KYM.Players;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class VoiceWeaponCombatModule : MonoBehaviour, IModule
    {
        [Serializable]
        private sealed class Binding
        {
            [SerializeField] private string _label;
            [SerializeField] private WeaponDataSO _weapon;

            public string Label => _label;
            public WeaponDataSO Weapon => _weapon;
        }

        [SerializeField] private VoiceWeapon _voiceSource;
        [SerializeField] private Weapon _weapon;
        [SerializeField] private PlayerRenderer _renderer;
        [Tooltip("Exact model labels, for example: 칼, 망치, 창. Each recognition requests one primary attack.")]
        [SerializeField] private Binding[] _bindings = Array.Empty<Binding>();

        private VoiceWeapon _subscribedVoice;
        private Weapon _subscribedWeapon;
        private WeaponDataSO _requestedWeapon;
        private int _pendingAttackCount;
        private bool _equipped;
        private bool _initialized;

        public int PendingAttackCount => _pendingAttackCount;
        public WeaponDataSO RequestedWeapon => _requestedWeapon;

        public void Initialize(ModuleOwner owner)
        {
            Unsubscribe();
            ClearRequests();
            if (_weapon == null)
                _weapon = owner.GetComponentInChildren<Weapon>();
            if (_renderer == null)
                _renderer = owner.GetModule<PlayerRenderer>() ?? owner.GetComponentInParent<PlayerRenderer>();
            if (_voiceSource == null)
                _voiceSource = FindAnyObjectByType<VoiceWeapon>();
            _initialized = true;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void Start()
        {
            // Weapon.Awake may run after the player's module initialization.
            if (_weapon == null)
                return;
            foreach (Binding binding in _bindings)
            {
                if (binding != null && binding.Weapon != null)
                    _weapon.Prewarm(binding.Weapon);
            }
        }

        private void OnEnable()
        {
            if (_initialized)
                Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ClearRequests();
        }

        private void Subscribe()
        {
            Unsubscribe();
            if (_voiceSource == null || _weapon == null)
                return;
            _subscribedVoice = _voiceSource;
            _subscribedWeapon = _weapon;
            _subscribedVoice.onStartSound.AddListener(HandleVoiceDetected);
            _subscribedWeapon.Changed += HandleWeaponChanged;
        }

        private void Unsubscribe()
        {
            if (_subscribedVoice != null)
                _subscribedVoice.onStartSound.RemoveListener(HandleVoiceDetected);
            if (_subscribedWeapon != null)
                _subscribedWeapon.Changed -= HandleWeaponChanged;
            _subscribedVoice = null;
            _subscribedWeapon = null;
        }

        private void HandleVoiceDetected(string label)
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f || _weapon == null ||
                !_weapon.isActiveAndEnabled || string.IsNullOrWhiteSpace(label))
                return;

            WeaponDataSO data = FindWeapon(label.Trim());
            if (data == null)
                return;
            if (data.Sprite == null)
            {
                Debug.LogWarning($"Voice weapon '{label}' needs a Sprite before it can be equipped.", this);
                return;
            }

            if (_requestedWeapon != data)
                _pendingAttackCount = 0;
            _requestedWeapon = data;
            if (_pendingAttackCount < int.MaxValue)
                _pendingAttackCount++;
            _equipped = !_weapon.IsChanging && _weapon.CurrentWeapon == data;
            _weapon.ChangeWeapon(data);
        }

        private WeaponDataSO FindWeapon(string label)
        {
            foreach (Binding binding in _bindings)
            {
                if (binding != null && string.Equals(binding.Label?.Trim(), label, StringComparison.Ordinal))
                    return binding.Weapon;
            }
            return null;
        }

        private void HandleWeaponChanged(WeaponDataSO previous, WeaponDataSO current)
        {
            _equipped = current == _requestedWeapon;
            // Weapon.Update may immediately start a later queued transition after this event.
            // Attack only from Update, once the final equipped weapon is stable.
        }

        private void Update()
        {
            if (_pendingAttackCount <= 0 || Time.timeScale <= 0f)
                return;
            if (_weapon == null || !_weapon.isActiveAndEnabled)
            {
                ClearRequests();
                return;
            }
            if (_weapon.IsChanging)
                return;
            if (!_equipped || _weapon.CurrentWeapon != _requestedWeapon)
            {
                // A manual or external equip request superseded the pending voice command.
                ClearRequests();
                return;
            }
            if (_renderer != null && _renderer.IsPlayingAnimation ||
                _weapon is MeleeWeapon melee && melee.IsAttacking)
                return;
            if (!_weapon.SupportsPrimaryAttack || _requestedWeapon.SkillType == WeaponSkillType.PunchBarrage)
            {
                Debug.LogWarning("Voice attack bindings require a weapon with a primary melee attack.", this);
                ClearRequests();
                return;
            }

            WeaponDataSO requested = _requestedWeapon;
            bool accepted = _weapon.TryAttack();
            if (_requestedWeapon != requested)
                return;
            if (accepted)
                _pendingAttackCount = Mathf.Max(0, _pendingAttackCount - 1);
            else
                ClearRequests(); // Invalid animation/configuration must not retry and log every frame.
        }

        private void ClearRequests()
        {
            _pendingAttackCount = 0;
            _requestedWeapon = null;
            _equipped = false;
        }
    }
}
