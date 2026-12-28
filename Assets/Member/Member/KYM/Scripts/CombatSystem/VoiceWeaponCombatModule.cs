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
        [Tooltip("Exact model labels, for example: 칼, 망치, 창, 퍽, 주먹. Aliases can share one weapon. Each recognition requests one melee attack.")]
        [SerializeField] private Binding[] _bindings = Array.Empty<Binding>();

        private VoiceWeapon _subscribedVoice;
        private WeaponDataSO _requestedWeapon;
        private int _pendingAttackCount;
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
            _subscribedVoice.onStartSound.AddListener(HandleVoiceDetected);
        }

        private void Unsubscribe()
        {
            if (_subscribedVoice != null)
                _subscribedVoice.onStartSound.RemoveListener(HandleVoiceDetected);
            _subscribedVoice = null;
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

            // Recognitions during the same attack are not future combo inputs.
            if (_weapon.AttackWeapon == data && IsAttackPlaying())
                return;
            if (_requestedWeapon == data && _pendingAttackCount > 0)
                return;
            _requestedWeapon = data;
            _pendingAttackCount = 1;
            _weapon.ChangeWeapon(data);
            TryExecutePendingAttack();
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

        private bool IsAttackPlaying()
        {
            return (_renderer != null && _renderer.IsPlayingAnimation) ||
                (_weapon is MeleeWeapon melee && melee.IsAttacking);
        }

        private void Update()
        {
            TryExecutePendingAttack();
        }

        private void TryExecutePendingAttack()
        {
            if (_pendingAttackCount <= 0 || Time.timeScale <= 0f)
                return;
            if (_weapon == null || !_weapon.isActiveAndEnabled)
            {
                ClearRequests();
                return;
            }
            if (_weapon.AttackWeapon != _requestedWeapon)
            {
                if (_weapon.IsChanging)
                    return;
                // A manual or external equip request superseded the pending voice command.
                ClearRequests();
                return;
            }
            if (IsAttackPlaying())
            {
                // A mouse attack or another module consumed the available attack opportunity.
                ClearRequests();
                return;
            }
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
        }
    }
}
