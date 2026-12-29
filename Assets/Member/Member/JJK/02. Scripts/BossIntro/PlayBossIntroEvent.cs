using GGMLib.EventSystem;
using UnityEngine;

namespace JJK.BossIntro
{
    // 사용법: effectChannel.RaiseEvent(new PlayBossIntroEvent("보스 이름", 보스스프라이트, 띠색));
    public class PlayBossIntroEvent : GameEvent
    {
        public readonly string bossName;
        public readonly Sprite portrait;
        public readonly Color color;

        public PlayBossIntroEvent(string bossName, Sprite portrait, Color color)
        {
            this.bossName = bossName;
            this.portrait = portrait;
            this.color = color;
        }
    }
}
