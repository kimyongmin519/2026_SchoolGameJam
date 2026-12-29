using UnityEngine;

namespace KYM.EffectSystem
{
    [RequireComponent(typeof(ParticleSystem))]
    [AddComponentMenu("KYM/Effects/Particle Effect")]
    public sealed class ParticleEffect : PooledEffect
    {
        private ParticleSystem[] _particles;
        private ParticleSystem.MinMaxGradient[] _startColors;

        private void Awake()
        {
            _particles = GetComponentsInChildren<ParticleSystem>(true);
            _startColors = new ParticleSystem.MinMaxGradient[_particles.Length];
            for (int i = 0; i < _particles.Length; i++)
            {
                ParticleSystem.MainModule main = _particles[i].main;
                _startColors[i] = main.startColor;
                // Pool activation must not start playback before event data is applied.
                main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        protected override void OnPlay(EffectPlayData data)
        {
            foreach (ParticleSystem particle in _particles)
            {
                if (particle.main.loop)
                {
                    Debug.LogWarning("Pooled particle effects must have Looping disabled, including children.", this);
                    Stop();
                    return;
                }
            }

            for (int i = 0; i < _particles.Length; i++)
            {
                ParticleSystem particle = _particles[i];
                particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = particle.main;
                // White keeps the prefab's original gradient; a supplied color overrides it.
                main.startColor = data.Color == Color.white ? _startColors[i] : new ParticleSystem.MinMaxGradient(data.Color);
                if (particle.gameObject.activeInHierarchy)
                    particle.Play(false);
            }
        }

        private void LateUpdate()
        {
            if (!IsPlaying)
                return;

            foreach (ParticleSystem particle in _particles)
            {
                if (particle.gameObject.activeInHierarchy && particle.IsAlive(false))
                    return;
            }

            Stop();
        }

        protected override void OnStop()
        {
            foreach (ParticleSystem particle in _particles)
            {
                if (particle != null)
                    particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
