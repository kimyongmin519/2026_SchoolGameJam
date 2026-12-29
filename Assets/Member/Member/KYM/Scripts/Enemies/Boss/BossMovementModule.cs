using GGMLib.ModuleSystems;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public abstract class BossMovementModule : MonoBehaviour, IModule
    {
        [SerializeField, Min(0f)] private float _speed = 3f;

        protected Boss Owner { get; private set; }
        protected float Speed => _speed;

        public void Initialize(ModuleOwner owner)
        {
            Owner = owner as Boss;
        }

        public abstract void Move(float deltaTime);

        public void SetVelocity(Vector2 velocity)
        {
            if (Owner != null && Owner.Body != null)
                Owner.Body.linearVelocity = isActiveAndEnabled ? velocity : Vector2.zero;
        }

        public void Stop()
        {
            SetVelocity(Vector2.zero);
        }

        protected virtual void OnDisable()
        {
            Stop();
        }
    }
}
