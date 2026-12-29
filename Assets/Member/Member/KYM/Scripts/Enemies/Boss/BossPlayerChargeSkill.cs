using System.Collections.Generic;
using KYM.CombatSystem;
using GGMLib.ModuleSystems;
using GGMLib.EventSystem;
using KYM.ScreenFeedbackSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossPlayerChargeSkill : BossAreaAttackSkill
    {
        [Header("돌진 준비")]
        [SerializeField, Min(0.01f)] private float _preparationTime = 2f;
        [SerializeField, Min(0f)] private float _retreatSpeed = 0.6f;
        [SerializeField] private float _startSpinSpeed = 90f;
        [SerializeField] private float _maximumSpinSpeed = 1080f;
        [Header("돌진")]
        [SerializeField, Min(0.01f)] private float _chargeSpeed = 20f;
        [SerializeField, Min(0f)] private float _startChargeSpeed = 2f;
        [SerializeField, Min(0f)] private float _accelerationTime = 0.6f;
        [SerializeField] private float _chargeSpinSpeed = 1440f;
        [Tooltip("진행 방향에 벽이 없을 때만 사용하는 최대 돌진 거리")]
        [SerializeField, Min(0.01f)] private float _chargeDistance = 8f;
        [SerializeField, Min(0f)] private float _lockBeforeDash = 0.15f;
        [SerializeField, Min(0.01f)] private float _wallStunDuration = 1.5f;
        [SerializeField] private LayerMask _wallLayers;
        [SerializeField, Min(0.001f)] private float _wallSkin = 0.02f;
        [SerializeField, Min(0.01f)] private float _rangeWidth = 1f;
        [SerializeField, Min(0.02f)] private float _minimumFlightTime = 4f;
        [SerializeField, Min(0.02f)] private float _maximumFlightTime = 7f;
        [SerializeField] private BossScaleMotionSettings _impactBounce = BossScaleMotionSettings.Impact;
        [Header("2페이즈 연속 돌진")]
        [Tooltip("첫 돌진을 포함한 2페이즈의 총 돌진 횟수입니다.")]
        [SerializeField, Min(1)] private int _phaseTwoChargeCount = 3;
        [SerializeField, Min(0.01f)] private float _repeatWarningTime = 0.35f;

        [Header("돌진 충돌 카메라 쉐이크")]
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private CameraShakeSettings _impactShake = new CameraShakeSettings
        {
            Duration = 0.28f,
            PositionAmplitude = new Vector2(0.22f, 0.22f),
            RotationAmplitude = 2f,
            Frequency = 30f,
            UseUnscaledTime = true
        };

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private readonly Vector2[] _rangeTargets = new Vector2[1];
        private AttackRangeIndicatorModule _indicator;
        private BossRenderer _renderer;
        private Vector2 _direction;
        private float _previousWindupElapsed;
        private float _plannedDistance;
        private float _chargeElapsed;
        private Vector2 _chargeStartPosition;
        private bool _hasWall;
        private Vector2 _chargeRangeEnd;
        private Collider2D[] _bodyColliders;
        private int _chargeCount;
        private int _chargeIndex;
        private bool _waitingForRepeat;
        private float _repeatElapsed;
        private float _legTimeLimit;
        private readonly List<(Collider2D self, Collider2D other)> _ignoredCollisions = new List<(Collider2D, Collider2D)>();
        public bool DirectionLocked { get; private set; }
        public Vector2 ChargeDirection => _direction;
        public event System.Action WindupStarted;
        public event System.Action ChargeStarted;
        public event System.Action ChargeEnded;
        public event System.Action WallImpacted;

        public bool TryContactDamage(Collider2D collider)
        {
            if (!TryDamageCollider(collider))
                return false;
            if (IsRunning && collider != null && _chargeIndex > 0 && !_waitingForRepeat)
            {
                IgnoreTargetCollisions(collider);
                ShakeImpact();
            }
            return true;
        }

        protected override float InitialCooldown => Random.Range(Mathf.Max(0.02f, _minimumFlightTime),
            Mathf.Max(0.02f, _minimumFlightTime, _maximumFlightTime));
        protected override bool ShouldTickCooldown => !IsRunning && isActiveAndEnabled &&
            Owner != null && Owner.CurrentState == BossStateType.Move;
        protected override float ActiveDuration => _chargeCount > 1 ? float.PositiveInfinity : _legTimeLimit;
        private float LegDuration => Mathf.Max(0f, _accelerationTime) + (_plannedDistance + _wallSkin * 2f) /
            Mathf.Max(0.01f, _chargeSpeed) + Time.fixedDeltaTime;
        protected override bool RequiresTargetDuringExecution => false;
        protected override float WindupDuration => _preparationTime;
        protected override bool IsTargetInRange(Boss boss) => true;

        protected override void OnStarted()
        {
            base.OnStarted();
            _chargeCount = Owner.Phases != null && Owner.Phases.CurrentPhase >= 2
                ? Mathf.Max(1, _phaseTwoChargeCount) : 1;
            _chargeIndex = 0;
            _waitingForRepeat = false;
            _previousWindupElapsed = 0f;
            DirectionLocked = _lockBeforeDash >= WindupDuration;
            _direction = Vector2.right;
            AimAtTarget();
            _indicator = Owner.GetModule<AttackRangeIndicatorModule>();
            _renderer = Owner.GetModule<BossRenderer>();
            _rangeTargets[0] = GetRangeEnd();
            _indicator?.Show(Owner.Body.position, _rangeTargets, _rangeWidth);
            WindupStarted?.Invoke();
        }

        private void AimAtTarget()
        {
            Vector2 offset = (Vector2)Owner.Target.position - Owner.Body.position;
            if (offset.sqrMagnitude > 0.0001f)
                _direction = offset.normalized;
        }

        private Vector2 GetRangeEnd()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_wallLayers);
            filter.useTriggers = false;
            _hits.Clear();
            Owner.Body.Cast(_direction, filter, _hits, Mathf.Infinity);
            float distance = float.PositiveInfinity;
            foreach (RaycastHit2D hit in _hits)
                if (hit.collider != null && !hit.collider.transform.IsChildOf(Owner.transform) &&
                    Vector2.Dot(_direction, hit.normal) < -0.0001f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - _wallSkin));
            _hasWall = !float.IsPositiveInfinity(distance);
            _plannedDistance = _hasWall ? distance : _chargeDistance;
            // Telegraph reaches the wall face; movement uses the boss shape's contact distance.
            _hits.Clear();
            Physics2D.Raycast(Owner.Body.position, _direction, filter, _hits, Mathf.Infinity);
            float visibleDistance = float.PositiveInfinity;
            foreach (RaycastHit2D hit in _hits)
                if (hit.collider != null && !hit.collider.transform.IsChildOf(Owner.transform))
                    visibleDistance = Mathf.Min(visibleDistance, hit.distance);
            return Owner.Body.position + _direction * (float.IsPositiveInfinity(visibleDistance) ? _plannedDistance : visibleDistance);
        }

        protected override void OnWindupTick(float elapsed)
        {
            if (!DirectionLocked)
            {
                float lockTime = Mathf.Max(0f, WindupDuration - _lockBeforeDash);
                AimAtTarget();
                DirectionLocked = elapsed >= lockTime;
            }
            float duration = Mathf.Max(0.01f, WindupDuration);
            float previousSpeed = Mathf.Lerp(_startSpinSpeed, _maximumSpinSpeed, _previousWindupElapsed / duration);
            float spinSpeed = Mathf.Lerp(_startSpinSpeed, _maximumSpinSpeed, elapsed / duration);
            Owner.Body.rotation += (previousSpeed + spinSpeed) * 0.5f * Mathf.Max(0f, elapsed - _previousWindupElapsed);
            _previousWindupElapsed = elapsed;
            Retreat();
            _indicator?.SetRay(0, Owner.Body.position, GetRangeEnd());
        }

        private void Retreat()
        {
            float deltaTime = Mathf.Max(0.0001f, Time.fixedDeltaTime);
            Vector2 retreatDirection = -_direction;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_wallLayers);
            filter.useTriggers = false;
            _hits.Clear();
            Owner.Body.Cast(retreatDirection, filter, _hits, _retreatSpeed * deltaTime + _wallSkin);
            float speed = _retreatSpeed;
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(Owner.transform) ||
                    Vector2.Dot(retreatDirection, hit.normal) >= -0.0001f)
                    continue;
                speed = Mathf.Min(speed, Mathf.Max(0f, hit.distance - _wallSkin) / deltaTime);
            }
            Owner.Movement.SetVelocity(retreatDirection * speed);
        }

        protected override void OnExecute()
        {
            BeginLeg();
        }

        private void BeginLeg()
        {
            Owner.Movement.Stop();
            _waitingForRepeat = false;
            _chargeIndex++;
            ResetHitTargets();
            DirectionLocked = true;
            _chargeElapsed = 0f;
            _chargeRangeEnd = GetRangeEnd();
            _legTimeLimit = LegDuration;
            _chargeStartPosition = Owner.Body.position;
            _bodyColliders = Owner.GetComponentsInChildren<Collider2D>();
            _indicator?.SetRay(0, Owner.Body.position, _chargeRangeEnd);
            ChargeStarted?.Invoke();
        }

        protected override void OnActiveTick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            if (_waitingForRepeat)
            {
                if (!Owner.HasTarget)
                {
                    Complete();
                    return;
                }
                _repeatElapsed += deltaTime;
                if (!DirectionLocked)
                {
                    AimAtTarget();
                    DirectionLocked = _repeatElapsed >= Mathf.Max(0f, _repeatWarningTime - _lockBeforeDash);
                }
                _indicator?.SetRay(0, Owner.Body.position, GetRangeEnd());
                if (_repeatElapsed >= _repeatWarningTime)
                    BeginLeg();
                return;
            }
            Owner.Body.rotation += _chargeSpinSpeed * deltaTime;
            _chargeElapsed += deltaTime;
            float progress = _accelerationTime <= 0f ? 1f : Mathf.Clamp01(_chargeElapsed / _accelerationTime);
            float speed = Mathf.Lerp(Mathf.Clamp(_startChargeSpeed, 0f, _chargeSpeed), _chargeSpeed,
                Mathf.SmoothStep(0f, 1f, progress));
            if (!_hasWall)
            {
                float remaining = _plannedDistance - Vector2.Dot(Owner.Body.position - _chargeStartPosition, _direction);
                if (remaining <= _wallSkin)
                {
                    FinishLeg(false);
                    return;
                }
                speed = Mathf.Min(speed, remaining / Mathf.Max(deltaTime, Time.fixedDeltaTime));
            }
            _indicator?.SetRay(0, Owner.Body.position, _chargeRangeEnd);
            float step = speed * deltaTime;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_wallLayers.value | DamageLayers.value);
            filter.useTriggers = true;
            _hits.Clear();
            Owner.Body.Cast(_direction, filter, _hits, step + _wallSkin);
            _hits.Sort((left, right) => left.distance.CompareTo(right.distance));
            float wallDistance = float.PositiveInfinity;
            foreach (RaycastHit2D hit in _hits)
                if (hit.collider != null && !hit.collider.isTrigger &&
                    Vector2.Dot(_direction, hit.normal) < -0.0001f &&
                    !hit.collider.transform.IsChildOf(Owner.transform) &&
                    (_wallLayers.value & (1 << hit.collider.gameObject.layer)) != 0)
                    wallDistance = Mathf.Min(wallDistance, hit.distance);

            foreach (RaycastHit2D hit in _hits)
            {
                if (!IsRunning)
                    return;
                if (hit.collider != null && hit.distance <= step && hit.distance < wallDistance &&
                    (_wallLayers.value & (1 << hit.collider.gameObject.layer)) == 0)
                    TryContactDamage(hit.collider);
            }
            if (!IsRunning)
                return;
            if (wallDistance <= step + _wallSkin)
            {
                Owner.Body.position += _direction * Mathf.Max(0f, wallDistance - _wallSkin);
                Owner.Movement.Stop();
                ShakeImpact();
                WallImpacted?.Invoke();
                Vector2 impactDirection = _direction;
                FinishLeg(true);
                if (_renderer != null && Owner != null && Owner.isActiveAndEnabled && !Owner.Health.IsDead)
                    _renderer.Bounce(impactDirection, _impactBounce);
                return;
            }
            if (_chargeCount > 1 && _chargeElapsed >= _legTimeLimit)
            {
                FinishLeg(false);
                return;
            }
            Owner.Movement.SetVelocity(_direction * speed);
        }

        private void FinishLeg(bool wallImpact)
        {
            ChargeEnded?.Invoke();
            Owner.Movement.Stop();
            RestoreIgnoredCollisions();
            if (_chargeIndex < _chargeCount && Owner.HasTarget)
            {
                _waitingForRepeat = true;
                ResetHitTargets();
                _repeatElapsed = 0f;
                DirectionLocked = false;
                AimAtTarget();
                _rangeTargets[0] = GetRangeEnd();
                _indicator?.Show(Owner.Body.position, _rangeTargets, _rangeWidth);
            }
            else if (wallImpact)
                Owner.Stun(_wallStunDuration);
            else
                Complete();
        }

        private void RestoreIgnoredCollisions()
        {
            foreach (var pair in _ignoredCollisions)
                if (pair.self != null && pair.other != null)
                    Physics2D.IgnoreCollision(pair.self, pair.other, false);
            _ignoredCollisions.Clear();
        }

        protected override void OnStopped(bool cancelled)
        {
            ChargeEnded?.Invoke();
            RestoreIgnoredCollisions();
            _waitingForRepeat = false;
            _indicator?.Hide();
            Owner.Movement.Stop();
            ResetCooldown();
        }

        private void ShakeImpact()
        {
            if (_screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _impactShake));
        }

        private void IgnoreTargetCollisions(Collider2D hit)
        {
            ModuleOwner actor = hit.GetComponentInParent<ModuleOwner>();
            Transform root = actor != null ? actor.transform :
                hit.attachedRigidbody != null ? hit.attachedRigidbody.transform : hit.transform;
            foreach (Collider2D other in root.GetComponentsInChildren<Collider2D>())
            {
                if (!other.enabled || !other.gameObject.activeInHierarchy || (_wallLayers.value & (1 << other.gameObject.layer)) != 0)
                    continue;
                foreach (Collider2D self in _bodyColliders)
                {
                    if (!self.enabled || self.attachedRigidbody != Owner.Body || Physics2D.GetIgnoreCollision(self, other))
                        continue;
                    Physics2D.IgnoreCollision(self, other, true);
                    _ignoredCollisions.Add((self, other));
                }
            }
        }
    }
}
