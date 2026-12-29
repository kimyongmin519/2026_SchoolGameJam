using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using UnityEngine;

namespace KYM.EffectSystem
{
    [DisallowMultipleComponent]
    [AddComponentMenu("KYM/Effects/Effect Create Manager")]
    public sealed class EffectCreateManager : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _effectChannel;
        [SerializeField] private List<PoolItemSO> _effects = new List<PoolItemSO>();

        private readonly HashSet<IEffect> _activeEffects = new HashSet<IEffect>();
        private readonly HashSet<PoolItemSO> _registeredEffects = new HashSet<PoolItemSO>();
        private PoolManagerSO _poolManager;
        private GameEventChannelSO _subscribedChannel;

        public int ActiveEffectCount => _activeEffects.Count;

        private void Awake()
        {
            // Each manager owns its pools; shared PoolItem assets contain only configuration.
            _poolManager = ScriptableObject.CreateInstance<PoolManagerSO>();
            _poolManager.name = $"{name} Effect Pools (Runtime)";
            foreach (PoolItemSO item in _effects)
            {
                if (item == null || _registeredEffects.Contains(item))
                    continue;

                if (item.prefab == null || !(item.prefab.GetComponent<IPoolable>() is IEffect))
                {
                    Debug.LogWarning($"Effect pool '{item.name}' needs an IEffect on the prefab root.", this);
                    continue;
                }

                _registeredEffects.Add(item);
                _poolManager.itemList.Add(item);
            }

            _poolManager.InitializePool(transform);
        }

        private void OnEnable()
        {
            _subscribedChannel = _effectChannel;
            if (_subscribedChannel != null)
                _subscribedChannel.AddListener<EffectCreateEvent>(HandleEffectCreate);
        }

        private void OnDisable()
        {
            if (_subscribedChannel != null)
                _subscribedChannel.RemoveListener<EffectCreateEvent>(HandleEffectCreate);
            _subscribedChannel = null;
            StopAllEffects();
        }

        private void OnDestroy()
        {
            if (_poolManager != null)
                Destroy(_poolManager);
        }

        private void HandleEffectCreate(EffectCreateEvent evt)
        {
            if (evt == null || !isActiveAndEnabled)
                return;

            if (evt.Effect == null || !_registeredEffects.Contains(evt.Effect))
            {
                Debug.LogWarning("Register the requested PoolItemSO in EffectCreateManager's Effects list.", this);
                return;
            }

            IEffect effect = _poolManager.Pop<IEffect>(evt.Effect);
            if (effect == null)
                return;

            _activeEffects.Add(effect);
            effect.Completed += HandleEffectCompleted;
            effect.Play(evt.Data);
            // Disabled or invalid effects must not remain checked out of the pool.
            if (!effect.IsPlaying)
                HandleEffectCompleted(effect);
        }

        private void HandleEffectCompleted(IEffect effect)
        {
            if (!_activeEffects.Remove(effect))
                return;

            effect.Completed -= HandleEffectCompleted;
            _poolManager.Push(effect);
        }

        public void StopAllEffects()
        {
            // Stop may synchronously raise Completed and modify the active set.
            foreach (IEffect effect in new List<IEffect>(_activeEffects))
            {
                effect.Stop();
                HandleEffectCompleted(effect);
            }
        }
    }
}
