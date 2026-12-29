using System;
using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossReflectMovement : BossMovementModule
    {
        [SerializeField] private Vector2 _initialDirection = new Vector2(1f, 0.65f);
        [SerializeField] private LayerMask _wallLayers;
        [SerializeField, Min(0.001f)] private float _skin = 0.02f;

        [Header("회전")]
        [SerializeField] private float rotateSpeed = 180f;
        [Header("반사 바운스")]
        [SerializeField] private BossScaleMotionSettings _reflectionBounce = BossScaleMotionSettings.Reflection;

        [Header("반사 파티클")]
        [SerializeField] private GameEventChannelSO _effectChannel;
        [SerializeField] private PoolItemSO _reflectionEffect;

        [Header("반사 카메라 쉐이크")]
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private CameraShakeSettings _reflectionShake = new CameraShakeSettings
        {
            Duration = 0.08f,
            PositionAmplitude = new Vector2(0.035f, 0.035f),
            RotationAmplitude = 0.2f,
            Frequency = 30f,
            UseUnscaledTime = true
        };

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private bool _hasDirection;

        public event Action<Vector2> Reflected;
        public Vector2 Direction { get; private set; }

        /// <summary>Changes flight direction. Stop() deliberately preserves it for skill recovery.</summary>
        public void SetDirection(Vector2 direction)
        {
            Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _hasDirection = true;
        }

        public override void Move(float deltaTime)
        {
            if (!isActiveAndEnabled || Owner == null || !Owner.isActiveAndEnabled || Owner.Health.IsDead)
            {
                Stop();
                return;
            }
            if (!_hasDirection)
                SetDirection(_initialDirection);

            var filter = new ContactFilter2D();
            filter.SetLayerMask(_wallLayers);
            filter.useTriggers = false;
            _hits.Clear();
            Owner.Body.Cast(Direction, filter, _hits, Speed * Mathf.Max(0f, deltaTime) + _skin);

            // Reflect all approaching faces at the nearest distance, including both sides of a corner.
            float nearest = float.PositiveInfinity;
            foreach (RaycastHit2D hit in _hits)
                if (hit.collider != null && !hit.collider.transform.IsChildOf(Owner.transform) &&
                    Vector2.Dot(Direction, hit.normal) < -0.0001f)
                    nearest = Mathf.Min(nearest, hit.distance);

            bool reflected = false;
            foreach (RaycastHit2D hit in _hits)
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(Owner.transform) ||
                    hit.distance > nearest + _skin || Vector2.Dot(Direction, hit.normal) >= -0.0001f)
                    continue;
                Direction = Vector2.Reflect(Direction, hit.normal).normalized;
                PlayReflectionEffect(hit);
                reflected = true;
            }
            SetVelocity(Direction * Speed);
            if (Owner.Body.linearVelocity.sqrMagnitude > 0f)
                Owner.Body.rotation += rotateSpeed * Mathf.Max(0f, deltaTime);
            if (reflected)
            {
                Owner.GetModule<BossRenderer>()?.Bounce(Direction, _reflectionBounce);
                if (_screenFeedbackChannel != null)
                    _screenFeedbackChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _reflectionShake));
                Reflected?.Invoke(Direction);
            }
        }

        private void PlayReflectionEffect(RaycastHit2D hit)
        {
            if (_effectChannel == null || _reflectionEffect == null)
                return;

            float angle = Mathf.Atan2(hit.normal.y, hit.normal.x) * Mathf.Rad2Deg;
            Vector3 position = hit.point + hit.normal * _skin;
            position.z = Owner.transform.position.z;
            var data = new EffectPlayData(position, Quaternion.Euler(0f, 0f, angle), Color.white);
            _effectChannel.RaiseEvent(new EffectCreateEvent(_reflectionEffect, data));
        }
    }
}
