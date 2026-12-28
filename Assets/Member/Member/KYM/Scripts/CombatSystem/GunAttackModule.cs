using System;
using GGMLib.ModuleSystems;
using KYM.Players;
using Member.Member.KYM.Scripts.CoreSystem.Animator;
using UnityEngine;

namespace KYM.CombatSystem
{
    [DisallowMultipleComponent]
    public class GunAttackModule : MonoBehaviour, IModule
    {
        [SerializeField] private Transform _firePoint;
        [SerializeField] private PlayerRenderer _renderer;
        [SerializeField, Min(0)] private int _animationLayer;

        private Weapon _weapon;
        private AgentTrigger _attackEvents;
        private Transform _ownerRoot;
        private WeaponDataSO _attackData;
        private bool _fired;
        private bool _hitEventKnown;
        private bool _usesHitEvent;

        public bool IsAttacking => _attackData != null;
        public Transform FirePoint => _firePoint;
        public event Action<Bullet> BulletFired;

        public void Initialize(ModuleOwner owner)
        {
            // The player's ModuleOwner also discovers modules nested under its weapon.
            if (!(owner is Weapon weapon))
                return;
            Unsubscribe();
            _weapon = weapon;
            if (_renderer == null)
                _renderer = _weapon.GetComponentInParent<PlayerRenderer>();
            if (_firePoint == null)
                _firePoint = _weapon.transform.Find("firePoint");
            if (_renderer != null)
            {
                _attackEvents = _renderer.GetComponent<AgentTrigger>();
                ModuleOwner wielder = _renderer.GetComponentInParent<ModuleOwner>();
                _ownerRoot = wielder != null ? wielder.transform : _renderer.transform;
            }
            else
                _ownerRoot = _weapon.transform;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            CancelAttack();
        }

        private void Subscribe()
        {
            Unsubscribe();
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished += HandleAnimationFinished;
            if (_attackEvents != null)
                _attackEvents.OnAttackEvent += Fire;
        }

        private void Unsubscribe()
        {
            if (_renderer != null)
                _renderer.AnimationPlaybackFinished -= HandleAnimationFinished;
            if (_attackEvents != null)
                _attackEvents.OnAttackEvent -= Fire;
        }

        public bool TryAttack()
        {
            if (!isActiveAndEnabled || _weapon == null || !_weapon.isActiveAndEnabled ||
                IsAttacking || _renderer == null || _renderer.IsPlayingAnimation)
                return false;
            WeaponDataSO data = _weapon.AttackWeapon;
            if (data == null || data.AttackType != WeaponAttackType.Projectile)
                return false;
            if (_firePoint == null || !_firePoint.IsChildOf(_weapon.transform) || data.BulletPrefab == null ||
                data.ComboAttacks.Count == 0 || data.ComboAttacks[0] == null)
            {
                Debug.LogWarning("Assign the gun's child Fire Point, Bullet Prefab and first Combo Attack animation.", this);
                return false;
            }
            if (!_renderer.TryPlayAnimation(data.ComboAttacks[0], _animationLayer))
                return false;

            _attackData = data;
            _fired = false;
            _hitEventKnown = false;
            _usesHitEvent = false;
            return true;
        }

        private void Update()
        {
            if (!IsAttacking)
                return;
            if (!CanContinue())
            {
                CancelAttack();
                return;
            }
            if (_renderer.TryGetAnimationProgress(out float progress, out bool hasHitEvent))
            {
                _hitEventKnown = true;
                _usesHitEvent = hasHitEvent && _attackEvents != null;
                if (!_usesHitEvent && progress >= _attackData.AttackHitNormalizedTime)
                    Fire();
                // A gun request fires one shot even if the authored clip loops.
                if (progress >= 1f && IsAttacking)
                    _renderer.CompleteAnimationPlayback();
            }
        }

        private bool CanContinue()
        {
            return isActiveAndEnabled && _weapon != null && _weapon.isActiveAndEnabled &&
                _attackData != null && _weapon.AttackWeapon == _attackData &&
                _renderer != null && _renderer.isActiveAndEnabled;
        }

        private void Fire()
        {
            if (_fired || !CanContinue() || _firePoint == null)
                return;
            _fired = true;
            Vector2 direction = _renderer.FacingDirection;
            Bullet bullet = Instantiate(_attackData.BulletPrefab, _firePoint.position,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            // Projectiles are world-space objects and keep flying when the gun transforms.
            if (!bullet.Launch(direction, _ownerRoot, _attackData))
            {
                Destroy(bullet.gameObject);
                return;
            }
            BulletFired?.Invoke(bullet);
        }

        private void HandleAnimationFinished(bool completed)
        {
            if (!IsAttacking)
                return;
            // A short/empty state can complete before Update observes its hit time.
            if (completed && !_fired && (!_hitEventKnown || !_usesHitEvent))
                Fire();
            _attackData = null;
        }

        public void CancelAttack()
        {
            bool wasAttacking = IsAttacking;
            _attackData = null;
            if (wasAttacking && _renderer != null)
                _renderer.CancelAnimationPlayback();
        }
    }
}
