using GGMLib.CoreLibrary;
using GGMLib.EventSystem;
using UnityEngine;

namespace JJK.Effect
{
    // FeedbackPlayer와 같은 오브젝트에 붙이면 피드백이 재생될 때 이펙트가 나옴 (적 피격, 사망 등)
    public class EffectFeedback : AbstractFeedback
    {
        [SerializeField] private GameEventChannelSO effectChannel;
        [SerializeField] private EffectType type = EffectType.HitCircle;
        [SerializeField] private Color color = Color.white;

        public override void CreateFeedback()
            => effectChannel.RaiseEvent(new PlayEffectEvent(transform.position, color, type));
    }
}
