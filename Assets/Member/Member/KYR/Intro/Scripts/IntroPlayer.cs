using System.Collections;
using JJK.SceneLoad;
using UnityEngine;
using UnityEngine.InputSystem;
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

        [Header("글자 속도")]
        [SerializeField, Min(0.01f)] private float letterTime = 0.1f;
        [SerializeField, Min(0f)] private float punctuationPause = 0.35f;

        [Header("효과음")]
        [SerializeField] private AudioClip typeSound;

        [Header("화면 연결 ")]
        [SerializeField] private RawImage picture;
        [SerializeField] private IntroText caption;

        private AudioSource audioSource;
        private int shownLetters;

        public int CurrentCut { get; private set; } = -1;

        private static bool SkipPressed => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            picture.enabled = false;
            caption.Show(string.Empty, TextAnchor.UpperLeft);
        }

        private IEnumerator Start()
        {
            yield return null;

            for (int i = 0; i < cuts.Length; i++)
            {
                CurrentCut = i;
                yield return PlayCut(cuts[i]);
            }

            picture.enabled = false;
            caption.Show(string.Empty, TextAnchor.UpperLeft);
            SceneLoader.Load("Assets/Member/Member/JJK/01. Scenes/Title.unity");
        }

        private IEnumerator PlayCut(IntroCut cut)
        {
            float typingEnd = TextDelay + TypingTime(cut.text);
            float duration = Mathf.Max(cut.duration, typingEnd + ReadTime);
            bool textStarted = false;
            float time = 0f;

            picture.texture = cut.picture;
            picture.enabled = cut.picture != null;
            if (cut.picture != null) picture.uvRect = VisibleArea(cut.picture);
            shownLetters = 0;

            while (time < duration)
            {
                picture.color = Color.Lerp(Color.black, Color.white, Brightness(time, duration));

                if (time >= TextDelay)
                {
                    if (!textStarted)
                    {
                        textStarted = true;
                        caption.Show(cut.text, cut.centerText ? TextAnchor.UpperCenter : TextAnchor.UpperLeft);
                    }
                    ShowLetters(cut.text, time - TextDelay);
                }

                yield return null;
                time += Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
                if (!SkipPressed) continue;
                if (shownLetters >= cut.text.Length) yield break;
                time = Mathf.Max(time, typingEnd);
            }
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

        private Rect VisibleArea(Texture2D texture)
        {
            Rect frame = picture.rectTransform.rect;
            float ratio = (float)texture.width / texture.height / (frame.width / frame.height);
            float width = Mathf.Min(1f, 1f / ratio);
            float height = Mathf.Min(1f, ratio);
            return new Rect((1f - width) * 0.5f, (1f - height) * 0.5f, width, height);
        }
    }
}
