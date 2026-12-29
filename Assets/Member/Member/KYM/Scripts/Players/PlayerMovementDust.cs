using GDH;
using GGMLib.ModuleSystems;
using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public sealed class PlayerMovementDust : MonoBehaviour, IModule
    {
        [SerializeField] private Material _material;
        [SerializeField] private SpriteRenderer _sortingSource;
        [SerializeField] private Vector2 _footOffset = new Vector2(0f, -0.45f);
        [SerializeField, Min(0.02f)] private float _distancePerParticle = 0.18f;
        [SerializeField] private Color _color = new Color(0.82f, 0.73f, 0.58f, 0.65f);
        [SerializeField] private Vector2 _lifetime = new Vector2(0.25f, 0.45f);
        [SerializeField] private Vector2 _size = new Vector2(0.05f, 0.12f);

        private ModuleOwner _owner;
        private PlayerMovementModule _movement;
        private HealthModule _health;
        private Rigidbody2D _body;
        private ParticleSystem _particles;
        private ParticleSystemRenderer _particleRenderer;
        private Vector2 _previousPosition;
        private float _distanceRemaining;

        public void Initialize(ModuleOwner owner)
        {
            _owner = owner;
            _movement = owner.GetModule<PlayerMovementModule>();
            _health = owner.GetModule<HealthModule>();
            _body = owner.GetComponent<Rigidbody2D>();
            EnsureParticles();
            ResetParticles();
        }

        private void EnsureParticles()
        {
            if (_particles != null)
                return;

            _particles = GetComponent<ParticleSystem>();
            if (_particles == null)
                _particles = gameObject.AddComponent<ParticleSystem>();
            _particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 128;
            main.startLifetime = new ParticleSystem.MinMaxCurve(_lifetime.x, _lifetime.y);
            main.startSize = new ParticleSystem.MinMaxCurve(_size.x, _size.y);
            main.startSpeed = 0f;
            main.startRotation = 0f;
            main.startColor = _color;
            main.gravityModifier = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = _particles.emission;
            emission.enabled = false;
            var shape = _particles.shape;
            shape.enabled = false;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
            var colorOverLifetime = _particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = gradient;

            var sizeOverLifetime = _particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0.9f), new Keyframe(1f, 0f)));

            _particleRenderer = GetComponent<ParticleSystemRenderer>();
            _particleRenderer.sharedMaterial = _material;
            _particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            _particleRenderer.alignment = ParticleSystemRenderSpace.World;
            _particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            _particleRenderer.receiveShadows = false;
        }

        private void FixedUpdate()
        {
            if (_body == null)
                return;

            Vector2 position = _body.position;
            Vector2 displacement = position - _previousPosition;
            Vector2 previousPosition = _previousPosition;
            _previousPosition = position;
            float distance = displacement.magnitude;

            // Ignore teleports and stopped movement, including pushing against a wall.
            if (!_owner.isActiveAndEnabled || _movement == null || !_movement.isActiveAndEnabled ||
                (_health != null && _health.IsDead) || distance < 0.001f || distance > 2f)
            {
                _distanceRemaining = 0f;
                return;
            }

            if (_sortingSource != null)
            {
                _particleRenderer.sortingLayerID = _sortingSource.sortingLayerID;
                _particleRenderer.sortingOrder = _sortingSource.sortingOrder - 1;
            }

            Vector2 direction = displacement / distance;
            Vector2 sideways = new Vector2(-direction.y, direction.x);
            float spacing = Mathf.Max(0.02f, _distancePerParticle);
            float nextDistance = spacing - _distanceRemaining;
            if (!_particles.isPlaying)
                _particles.Play(false);

            // Distribute particles along the travelled path, even during a fast dash.
            for (int count = 0; nextDistance <= distance && count < 16; count++)
            {
                Vector2 spawnPosition = previousPosition + direction * nextDistance + _footOffset;
                spawnPosition += sideways * Random.Range(-0.12f, 0.12f);
                Vector2 velocity = -direction * Random.Range(0.3f, 0.8f)
                    + sideways * Random.Range(-0.25f, 0.25f) + Vector2.up * 0.15f;
                var particle = new ParticleSystem.EmitParams
                {
                    position = new Vector3(spawnPosition.x, spawnPosition.y, _body.transform.position.z),
                    velocity = velocity
                };
                _particles.Emit(particle, 1);
                nextDistance += spacing;
            }

            _distanceRemaining = (_distanceRemaining + distance) % spacing;
        }

        private void OnEnable()
        {
            ResetParticles();
        }

        private void OnDisable()
        {
            ResetParticles();
        }

        private void ResetParticles()
        {
            _distanceRemaining = 0f;
            if (_body != null)
                _previousPosition = _body.position;
            if (_particles != null)
                _particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
