using System;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using UnityEngine;

namespace JJK.Effect
{
    public abstract class AbstractEffect : AbstractMonoPoolable, IEffect
    {
        private PoolManagerSO _poolManager;

        public event Action<IEffect> Completed;
        public bool IsPlaying { get; private set; }

        // 이펙트는 오른쪽(+X)을 향하도록 만들고, 여기서 direction 쪽으로 회전함
        public void Play(Vector3 position, Vector2 direction, Color color, PoolManagerSO poolManager)
        {
            if (IsPlaying)
            {
                IsPlaying = false;
                OnStop();
            }

            _poolManager = poolManager;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            IsPlaying = true;
            OnPlay(color);
        }

        public void Play(EffectPlayData data)
        {
            Play(data.Position, data.Rotation * Vector3.right, data.Color, null);
        }

        public void Stop()
        {
            Finish();
        }

        protected abstract void OnPlay(Color color);

        protected virtual void OnStop()
        {
        }

        // 완료 구독자가 풀 반환을 담당하고, 단독 사용 시에는 전달된 풀로 돌아감.
        protected void Finish()
        {
            if (!IsPlaying)
                return;

            IsPlaying = false;
            OnStop();

            Action<IEffect> completed = Completed;
            if (completed != null)
                completed(this);
            else if (_poolManager != null)
                _poolManager.Push(this);
        }

        protected virtual void OnDisable()
        {
            Stop();
        }
    }
}
