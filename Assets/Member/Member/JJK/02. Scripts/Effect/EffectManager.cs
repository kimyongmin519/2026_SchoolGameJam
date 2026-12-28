using System;
using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.ObjectPool.Runtime;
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

        private void Awake() => effectPoolManager.InitializePool(transform);

        private void OnEnable() => effectChannel.AddListener<PlayEffectEvent>(HandlePlayEffect);

        private void OnDisable() => effectChannel.RemoveListener<PlayEffectEvent>(HandlePlayEffect);

        private void HandlePlayEffect(PlayEffectEvent evt)
        {
            PoolItemSO poolItem = effects.Find(entry => entry.type == evt.type).poolItem;
            AbstractEffect effect = poolItem == null ? null : effectPoolManager.Pop<AbstractEffect>(poolItem);

            if (effect == null)
            {
                Debug.LogWarning($"{evt.type} 이펙트가 EffectManager 또는 EffectPoolManager에 등록되지 않았습니다.", this);
                return;
            }

            effect.Play(evt.position, evt.direction, evt.color, effectPoolManager);
        }

        [ContextMenu("Test Hit Circle (Play Mode)")]
        private void TestHitCircle() => effectChannel.RaiseEvent(new PlayEffectEvent(Vector3.zero, Color.red));
    }
}
