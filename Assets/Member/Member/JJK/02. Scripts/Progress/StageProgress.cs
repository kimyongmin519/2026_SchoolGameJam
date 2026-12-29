using System;
using System.Collections.Generic;
using UnityEngine;

namespace JJK.Progress
{
    // 이번 플레이의 보스 클리어 기록. Title에서 새 게임을 시작하면 초기화한다.
    public static class StageProgress
    {
        public const string TitleScene = "Assets/Member/Member/JJK/01. Scenes/Title.unity";
        public const string ProgressScene = "Assets/Member/Member/JJK/01. Scenes/Progress Scene.unity";
        public const string WordChoiceScene = "Assets/Member/Member/GDH/00.Scenes/WordChoice Scene.unity";
        public const string TutorialScene = "Assets/Member/Member/GDH/00.Scenes/Tutorial Scene.unity";

        private static readonly string[] BossScenes =
        {
            "Assets/Member/Member/KYM/00.Scenes/SpikeBoss Scene.unity",
            "Assets/Member/Member/KYM/00.Scenes/NerdBoss Scene.unity",
            "Assets/Member/Member/KYM/00.Scenes/SpikeBoss MK2 Scene.unity",
            "Assets/Member/Member/KYM/00.Scenes/NerdBoss MK2 Scene.unity"
        };
        private static readonly List<string> ClearedScenes = new();

        public static IReadOnlyList<string> ClearedBossScenes { get; } = ClearedScenes.AsReadOnly();
        public static int StageCount => BossScenes.Length;
        public static int ClearedCount => ClearedScenes.Count;
        public static bool HasNextBoss => ClearedCount < StageCount;
        public static string CurrentBossScene => HasNextBoss ? BossScenes[ClearedCount] : null;
        // 진행도 화면에서 이미 연출까지 보여준 라운드 수
        public static int ShownCount { get; set; }

        public static bool IsBossScene(string scenePath) => Array.IndexOf(BossScenes, scenePath) >= 0;

        // 현재 차례의 보스만 한 번 기록한다. 중복 사망 알림이나 다른 씬은 진행도를 올리지 않는다.
        public static bool TryClearBoss(string scenePath)
        {
            if (!HasNextBoss || !string.Equals(CurrentBossScene, scenePath, StringComparison.Ordinal))
                return false;

            ClearedScenes.Add(scenePath);
            return true;
        }

        public static void Clear() => TryClearBoss(CurrentBossScene);

        // 새 게임을 시작할 때, 그리고 에디터에서 Play를 다시 누를 때 처음부터
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetProgress()
        {
            ClearedScenes.Clear();
            ShownCount = 0;
        }
    }
}
