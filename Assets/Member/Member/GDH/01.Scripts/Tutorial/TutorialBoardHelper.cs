using System;
using System.Collections;
using UnityEngine;

namespace GDH
{
    /// <summary>WordBoardHelper의 튜토리얼용 복사본. 조건 룰렛의 길이와 섞이는 순서가 항상 같다.</summary>
    public class TutorialBoardHelper : MonoBehaviour
    {
        private const float RouletteInterval = 0.025f;
        private const int RouletteSeed = 11;

        public Action<string> OnTextChange;
        public Action<float> OnTimeChanged;
        public Action OnBoardStarted;
        public Action OnBoardTimeEnded;

        [Tooltip("단어판이 보인 뒤 단어를 고를 수 있는 시간(초)")]
        [SerializeField, Min(0.1f)] private float timeLimit = 10.9f;
        [SerializeField, Min(0f)] private float rouletteDuration = 1.5f;
        [SerializeField] private GDHSoundPlayer soundPlayer;

        private Coroutine _running;

        public float RemainingTime { get; private set; }

        public void BoardStart(string conditionText)
        {
            Stop();
            _running = StartCoroutine(RunRoulette(conditionText));
        }

        public void TimerStart()
        {
            Stop();
            _running = StartCoroutine(RunTimer());
        }

        public void Stop()
        {
            if (_running != null) StopCoroutine(_running);
            _running = null;
        }

        public void PlaySound(string soundName) => soundPlayer.PlaySound(soundName);

        private IEnumerator RunRoulette(string conditionText)
        {
            var random = new System.Random(RouletteSeed);
            var wait = new WaitForSeconds(RouletteInterval);
            int steps = Mathf.RoundToInt(rouletteDuration / RouletteInterval);
            for (int left = steps; left > 0; left--)
            {
                // 끝나 갈수록 앞 글자부터 하나씩 제자리를 찾는다.
                int settled = Mathf.Max(0, conditionText.Length - left);
                OnTextChange?.Invoke(GetShuffledString(conditionText, settled, random));
                PlaySound(settled > 0 ? "Type" : "Beep");
                yield return wait;
            }

            OnTextChange?.Invoke(conditionText);
            PlaySound("Roll");
            _running = null;
            OnBoardStarted?.Invoke();
        }

        private IEnumerator RunTimer()
        {
            PlaySound("Tick");
            float count = 0f;
            for (RemainingTime = timeLimit; RemainingTime > 0f; RemainingTime -= Time.deltaTime)
            {
                count += Time.deltaTime;
                if (count >= 1f)
                {
                    count -= 1f;
                    PlaySound("Tick");
                }
                OnTimeChanged?.Invoke(RemainingTime);
                yield return null;
            }

            RemainingTime = 0f;
            OnTimeChanged?.Invoke(RemainingTime);
            _running = null;
            PlaySound("TimeOut");
            OnBoardTimeEnded?.Invoke();
        }

        private static string GetShuffledString(string original, int settled, System.Random random)
        {
            char[] chars = original.ToCharArray();
            for (int i = chars.Length - 1; i > settled; i--)
            {
                int j = random.Next(settled, i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars);
        }
    }
}
