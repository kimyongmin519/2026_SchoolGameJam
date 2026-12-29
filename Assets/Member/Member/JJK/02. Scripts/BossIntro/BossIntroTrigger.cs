using System.Collections;
using GGMLib.EventSystem;
using UnityEngine;

namespace JJK.BossIntro
{
    // 보스 프리팹에 붙이면 보스가 등장할 때 인트로가 나옴
    public class BossIntroTrigger : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO effectChannel;
        [SerializeField, TextArea] private string bossName;
        [SerializeField] private Sprite portrait;
        [SerializeField] private Color color = new(0.2f, 0.5f, 0.16f);

        private IEnumerator Start()
        {
            // 씬 로딩으로 길어진 첫 프레임에 등장 연출이 건너뛰어지지 않게 함
            yield return null;
            Play();
        }

        [ContextMenu("Play (Play Mode)")]
        private void Play() => effectChannel.RaiseEvent(new PlayBossIntroEvent(bossName, portrait, color));
    }
}
