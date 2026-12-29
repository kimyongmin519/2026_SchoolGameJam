using System;
using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
using KYM.EffectSystem;
using UnityEngine;

namespace JJK.Effect
{
    public class EffectManager : MonoBehaviour
    {
        [Serializable]
        private struct EffectEntry
        {
            public EffectType type;
            public PoolItemSO poolItem;
        }

        [SerializeField] private GameEventChannelSO effectChannel;
        // 여기서 직접 초기화하므로 PoolInitializer와 같은 에셋을 공유하면 안 됨
        [SerializeField] private PoolManagerSO effectPoolManager;
        [SerializeField] private List<EffectEntry> effects = new();

        private readonly HashSet<IEffect> _activeEffects = new HashSet<IEffect>();

        private void Awake()
        {
            if (effectPoolManager != null)
                effectPoolManager.InitializePool(transform);
        }

        private void OnEnable()
        {
            if (effectChannel != null)
                effectChannel.AddListener<PlayEffectEvent>(HandlePlayEffect);
        }

        private void OnDisable()
        {
            if (effectChannel != null)
                effectChannel.RemoveListener<PlayEffectEvent>(HandlePlayEffect);
            StopAllEffects();
        }

        private void HandlePlayEffect(PlayEffectEvent evt)
        {
            EffectEntry entry = effects.Find(item => item.type == evt.type);
            PoolItemSO poolItem = entry.poolItem;
            IEffect effect = poolItem == null || effectPoolManager == null
                ? null
                : effectPoolManager.Pop<IEffect>(poolItem);

            if (effect == null)
            {
                Debug.LogWarning($"{evt.type} 이펙트가 EffectManager 또는 EffectPoolManager에 등록되지 않았습니다.", this);
                return;
            }

            float angle = Mathf.Atan2(evt.direction.y, evt.direction.x) * Mathf.Rad2Deg;
            var data = new EffectPlayData(evt.position, Quaternion.Euler(0f, 0f, angle), evt.color);
            _activeEffects.Add(effect);
            effect.Completed += HandleEffectCompleted;
            effect.Play(data);
            if (!effect.IsPlaying)
                HandleEffectCompleted(effect);
        }

        private void HandleEffectCompleted(IEffect effect)
        {
            if (!_activeEffects.Remove(effect))
                return;

            effect.Completed -= HandleEffectCompleted;
            effectPoolManager.Push(effect);
        }

        private void StopAllEffects()
        {
            foreach (IEffect effect in new List<IEffect>(_activeEffects))
            {
                effect.Stop();
                HandleEffectCompleted(effect);
            }
        }

        [ContextMenu("Test Hit Circle (Play Mode)")]
        private void TestHitCircle() => effectChannel.RaiseEvent(new PlayEffectEvent(Vector3.zero, Color.red));
    }
}
