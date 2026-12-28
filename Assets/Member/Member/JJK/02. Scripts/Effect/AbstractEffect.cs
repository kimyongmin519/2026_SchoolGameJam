using GGMLib.ObjectPool.Runtime;
using UnityEngine;

namespace JJK.Effect
{
    public abstract class AbstractEffect : AbstractMonoPoolable
    {
        private PoolManagerSO _poolManager;

        // 이펙트는 오른쪽(+X)을 향하도록 만들고, 여기서 direction 쪽으로 회전함
        public void Play(Vector3 position, Vector2 direction, Color color, PoolManagerSO poolManager)
        {
            _poolManager = poolManager;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            OnPlay(color);
        }

        protected abstract void OnPlay(Color color);

        // 자식 클래스는 연출이 끝나면 한 번 호출해서 풀로 돌아갈 것
        protected void Finish() => _poolManager.Push(this);
    }
}
