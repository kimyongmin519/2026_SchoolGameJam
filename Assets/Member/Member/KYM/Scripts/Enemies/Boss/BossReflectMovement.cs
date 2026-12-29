using System;
using System.Collections.Generic;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossReflectMovement : BossMovementModule
    {
        [SerializeField] private Vector2 _initialDirection = new Vector2(1f, 0.65f);
        [SerializeField] private LayerMask _wallLayers;
        [SerializeField, Min(0.001f)] private float _skin = 0.02f;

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
                reflected = true;
            }
            SetVelocity(Direction * Speed);
            if (reflected)
                Reflected?.Invoke(Direction);
        }
    }
}
