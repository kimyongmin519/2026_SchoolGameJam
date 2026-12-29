using System.Collections.Generic;
using UnityEngine;

namespace GGMLib.ObjectPool.Runtime
{
    [CreateAssetMenu(fileName = "PoolManager so", menuName = "Lib/Pool/PoolManager", order = 5)]
    public class PoolManagerSO : ScriptableObject
    {
        public List<PoolItemSO> itemList = new();

        private Dictionary<PoolItemSO, Pool> _poolDict;
        private Transform _rootTrm;

        public void InitializePool(Transform rootTrm)
        {
            _rootTrm = rootTrm;
            _poolDict = new Dictionary<PoolItemSO, Pool>();

            foreach (PoolItemSO poolItem in itemList)
            {
                if (poolItem == null || _poolDict.ContainsKey(poolItem)) continue;
                if (poolItem.prefab == null)
                {
                    Debug.LogWarning($"Pool prefab is missing for '{poolItem.name}'.", poolItem);
                    continue;
                }

                if (!poolItem.prefab.TryGetComponent<IPoolable>(out var poolable))
                {
                    Debug.LogWarning($"Pool prefab for '{poolItem.name}' needs an IPoolable component.", poolItem);
                    continue;
                }

                Pool pool = new Pool(poolable, _rootTrm, poolItem);
                _poolDict.Add(poolItem, pool);
            }
        }

        public T Pop<T>(PoolItemSO poolItem) where T : IPoolable
        {
            if (poolItem == null) return default;
            if (_rootTrm == null || _poolDict == null)
            {
                Debug.LogWarning("풀매니저 초기화가 안된상태입니다. 강제로 만듭니다.");
                GameObject go = new GameObject("PoolMono");
                InitializePool(go.transform);
            }

            if (_poolDict.TryGetValue(poolItem, out Pool pool))
            {
                return (T)pool.Pop();
            }
            return default;
        }

        public void Push(IPoolable item)
        {
            if (item == null || item.GameObject == null || item.PoolItem == null || _poolDict == null)
                return;

            if (_poolDict.TryGetValue(item.PoolItem, out Pool pool))
                pool.Push(item);
        }
    }
}