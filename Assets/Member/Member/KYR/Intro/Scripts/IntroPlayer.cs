using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KYR
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class IntroPlayer : MonoBehaviour
    {
        private const float FadeInTime = 0.47f;
        private const int FadeInSteps = 7;
        private const float FadeOutTime = 0.33f;
        private const float BlackTime = 0.13f;
        private const float TextDelay = 0.13f;
        private const float ReadTime = 1f;
        private const float MaxFrameTime = 0.1f;

        [Header("컷 (위에서부터 순서대로 재생)")]
        [SerializeField] private IntroCut[] cuts;

        [Header("타이틀")]
        [SerializeField, Tooltip("넣으면 제목 글자 대신 이 그림이 나옵니다.")] private Texture2D titleLogo;
        [SerializeField] private string titleText = "게임 제목";
        [SerializeField] private string promptText = "[ PRESS SPACE ]";
        [SerializeField, Min(0f)] private float promptDelay = 2.4f;
        [SerializeField, Tooltip("Build Profiles의 Scene List에 들어 있는 씬 이름")] private string nextSceneName;

        [Header("글자 속도")]
        [SerializeField, Min(0.01f)] private float letterTime = 0.1f;
        [SerializeField, Min(0f)] private float punctuationPause = 0.35f;

        [Header("효과음 (배경음악은 Audio Source의 Audio Resource에)")]
        [SerializeField] private AudioClip typeSound;
        [SerializeField] private AudioClip titleSound;

        [Header("화면 연결 (건드리지 않아도 됨)")]
        [SerializeField] private RawImage picture;
        [SerializeField] private IntroText caption;
        [SerializeField] private RawImage logo;
        [SerializeField] private Text title;
        [SerializeField] private Text prompt;

        private AudioSource audioSource;
        private int shownLetters;

        public int CurrentCut { get; private set; } = -1;
        public bool IsTitle { get; private set; }

        private static bool SkipPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            picture.enabled = false;
            caption.Show(string.Empty, TextAnchor.UpperLeft);
            logo.enabled = false;
            title.enabled = false;
            prompt.enabled = false;
        }

        private IEnumerator Start()
        {
            yield return null;

            for (int i = 0; i < cuts.Length; i++)
            {
                CurrentCut = i;
                yield return PlayCut(cuts[i]);
            }

            yield return PlayTitle();
        }

        private IEnumerator PlayCut(IntroCut cut)
        {
            float duration = Mathf.Max(cut.duration, TextDelay + TypingTime(cut.text) + ReadTime);
            bool textStarted = false;
            float time = 0f;

            picture.texture = cut.picture;
            picture.enabled = cut.picture != null;

            while (time < duration)
            {
                picture.color = Color.Lerp(Color.black, Color.white, Brightness(time, duration));
                if (cut.picture != null) picture.uvRect = VisibleArea(cut, time);

                if (time >= TextDelay)
                {
                    if (!textStarted)
                    {
                        textStarted = true;
                        shownLetters = 0;
                        caption.Show(cut.text, cut.centerText ? TextAnchor.UpperCenter : TextAnchor.UpperLeft);
                    }
                    ShowLetters(cut.text, time - TextDelay);
                }

                yield return null;
                if (SkipPressed) yield break;
                time += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
            }
        }

        private IEnumerator PlayTitle()
        {
            IsTitle = true;
            audioSource.Stop();
            picture.enabled = false;
            caption.Show(string.Empty, TextAnchor.UpperLeft);

            logo.texture = titleLogo;
            logo.enabled = titleLogo != null;
            if (titleLogo != null) FitLogo();
            title.text = titleText;
            title.enabled = titleLogo == null;
            prompt.text = promptText;
            if (titleSound != null) audioSource.PlayOneShot(titleSound);

            float time = 0f;
            do
            {
                yield return null;
                time += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
                prompt.enabled = time >= promptDelay;
            }
            while (!SkipPressed);

            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
                SceneManager.LoadScene(nextSceneName);
            else
                Debug.LogError($"인트로 다음 씬 '{nextSceneName}'을(를) 열 수 없습니다. 이름을 확인하고 Build Profiles의 Scene List에 추가하세요.", this);
        }

        private void ShowLetters(string text, float time)
        {
            int count = 0;
            float next = 0f;
            while (count < text.Length && next <= time)
            {
                next += LetterDelay(text, count);
                count++;
            }
            if (count == shownLetters) return;

            if (typeSound != null && !char.IsWhiteSpace(text[count - 1])) audioSource.PlayOneShot(typeSound);
            shownLetters = count;
            caption.SetVisibleCount(count);
        }

        private float TypingTime(string text)
        {
            float total = 0f;
            for (int i = 0; i < text.Length; i++) total += LetterDelay(text, i);
            return total;
        }

        private float LetterDelay(string text, int index)
        {
            return letterTime + (text[index] is ',' or '.' or '!' or '?' ? punctuationPause : 0f);
        }

        private static float Brightness(float time, float duration)
        {
            if (time < FadeInTime) return Mathf.Floor(time / FadeInTime * FadeInSteps) / FadeInSteps;
            return Mathf.Clamp01((duration - BlackTime - time) / FadeOutTime);
        }

        private Rect VisibleArea(IntroCut cut, float time)
        {
            Rect frame = picture.rectTransform.rect;
            float ratio = (float)cut.picture.width / cut.picture.height / (frame.width / frame.height);
            float width = Mathf.Min(1f, 1f / ratio);
            float height = Mathf.Min(1f, ratio);
            float scroll = cut.scrollTime > 0f ? Mathf.Clamp01((time - cut.scrollDelay) / cut.scrollTime) : 0.5f;
            return new Rect((1f - width) * 0.5f, (1f - height) * scroll, width, height);
        }

        private void FitLogo()
        {
            Vector2 area = logo.rectTransform.rect.size;
            float scale = Mathf.Min(area.x / titleLogo.width, area.y / titleLogo.height);
            logo.rectTransform.sizeDelta = new Vector2(titleLogo.width, titleLogo.height) * scale;
        }
    }
}
