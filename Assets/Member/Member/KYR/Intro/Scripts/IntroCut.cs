using System;
using UnityEngine;

namespace KYR
{
    [Serializable]
    public sealed class IntroCut
    {
        [Tooltip("비워 두면 검은 화면에 글자만 나옵니다.")]
        public Texture2D picture;
        [TextArea(2, 4), Tooltip("비워 두면 그림만 나옵니다. 줄바꿈은 Enter로 직접 넣습니다.")]
        public string text;
        [Tooltip("글자를 가운데로 정렬합니다.")]
        public bool centerText;
        [Min(1f), Tooltip("이 컷이 나오는 시간(초). 글자가 다 안 나왔으면 자동으로 늘어납니다.")]
        public float duration = 5.3f;
    }
}
