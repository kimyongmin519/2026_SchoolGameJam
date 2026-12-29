using UnityEngine;

namespace JJK.Progress
{
    // 사용법: 보스를 잡으면 StageProgress.Clear(); 를 부르고 SceneLoader.Load("Progress Scene");
    public static class StageProgress
    {
        // 지금까지 클리어한 라운드 수
        public static int ClearedCount { get; private set; }
        // 진행도 화면에서 이미 연출까지 보여준 라운드 수
        public static int ShownCount { get; set; }

        public static void Clear() => ClearedCount++;

        // 새 게임을 시작할 때, 그리고 에디터에서 Play를 다시 누를 때 처음부터
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetProgress()
        {
            ClearedCount = 0;
            ShownCount = 0;
        }
    }
}
