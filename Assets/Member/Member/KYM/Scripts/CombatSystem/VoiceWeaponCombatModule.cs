using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class VoiceWeaponCombatModule : MonoBehaviour, IModule
    {
        [SerializeField] private VoiceWeapon _voiceSource;
        [SerializeField] private TextWeaponModule _weapon;
        [SerializeField] private bool _attackOnInjection = true;
        private VoiceWeapon _subscribedVoice;
        private bool _initialized;

        public void Initialize(ModuleOwner owner)
        {
            Unsubscribe();
            if (_weapon == null)
                _weapon = owner.GetComponentInChildren<TextWeaponModule>();
            if (_voiceSource == null)
                _voiceSource = FindAnyObjectByType<VoiceWeapon>();
            _initialized = true;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            if (_initialized)
                Subscribe();
        }

        private void Subscribe()
        {
            Unsubscribe();
            if (_voiceSource == null)
                return;
            _subscribedVoice = _voiceSource;
            _subscribedVoice.onStartSound.AddListener(InjectText);
        }

        public void InjectText(string text)
        {
            if (!isActiveAndEnabled || _weapon == null || !_weapon.isActiveAndEnabled ||
                Time.timeScale <= 0f || string.IsNullOrWhiteSpace(text))
                return;
            _weapon.SetText(text);
            if (_attackOnInjection)
                _weapon.TryAttack();
        }

        private void Unsubscribe()
        {
            if (_subscribedVoice != null)
                _subscribedVoice.onStartSound.RemoveListener(InjectText);
            _subscribedVoice = null;
        }

        private void OnDisable()
        {
            Unsubscribe();
        }
    }
}
