using System;
using UnityEngine;

namespace GDH
{
    /// <summary>튜토리얼 한 단계에서 안내창에 보여 줄 글.</summary>
    [Serializable]
    public class TutorialGuideText
    {
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 3)] private string description;
        [Tooltip("플레이어가 직접 해야 할 일")]
        [SerializeField, TextArea(1, 2)] private string task;
        [SerializeField, TextArea(1, 2)] private string success;

        public string Title => title;
        public string Description => description;
        public string Task => task;
        public string Success => success;
    }
}
