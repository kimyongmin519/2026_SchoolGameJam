using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace GDH
{
    public class WordBoardHelper : MonoBehaviour
    {
        public Action<string> OnTextChange;
        public Action<float> OnTimeChanged;
        public Action OnBoardStarted;
        public Action OnBoardSelected;
        public Action OnBoardTimeEnded;

        [Tooltip("단어판이 보인 뒤 단어를 고를 수 있는 시간(초)")]
        [SerializeField, Min(0.1f)] private float timeLimit = 15f;
        [SerializeField] private GDHSoundPlayer soundPlayer;       // TEMP

        private string _conditionText;
        private Coroutine _timer;

        public float RemainingTime { get; private set; }

        public async void BoardStart(string conditionText)
        {
            _conditionText = conditionText;
            await BoardStarterAsync();
            soundPlayer.PlaySound("Roll");
            OnBoardStarted?.Invoke();
        }
        public void TimerStart()
        {
            TimerStop();
            _timer = StartCoroutine(RunTimer());
        }
        public void TimerStop()
        {
            if (_timer != null) StopCoroutine(_timer);
            _timer = null;
        }
        public void HandleTextResult(string word, float power)
        {
            TimerStop();
            soundPlayer.PlaySound("Success");
            OnBoardSelected?.Invoke();
        }
        private IEnumerator RunTimer()
        {
            soundPlayer.PlaySound("Tick");
            float count = 0f;
            for (RemainingTime = timeLimit; RemainingTime > 0f; RemainingTime -= Time.deltaTime)
            {
                count += Time.deltaTime;
                if(count >= 1f)
                {
                    count = 0f;
                    soundPlayer.PlaySound("Tick");
                }
                OnTimeChanged?.Invoke(RemainingTime);
                yield return null;
            }

            RemainingTime = 0f;
            OnTimeChanged?.Invoke(RemainingTime);
            _timer = null;
            soundPlayer.PlaySound("TimeOut");
            OnBoardTimeEnded?.Invoke();
        }
        private const int interval = 25;
        private async Task BoardStarterAsync()
        {
            float time = UnityEngine.Random.Range(500/interval, 3000/interval) * interval;
            int cnt = 0;
            while (time > 0)
            {
                int start = (int)(time / interval < _conditionText.Length ? ++cnt : 0);
                OnTextChange?.Invoke(GetShuffledString(_conditionText, start));
                await Task.Delay(interval);
                string a = time / interval < _conditionText.Length ? "Type" : "Beep";
                soundPlayer.PlaySound(a);
                time -= interval;
            }
            OnTextChange?.Invoke(_conditionText);
        }
        private string GetShuffledString(string original, int e)
        {
            char[] chars = original.ToCharArray();
            for (int i = chars.Length - 1; i > e; i--)
            {
                int j = UnityEngine.Random.Range(e, i + 1);
                char temp = chars[i];
                chars[i] = chars[j];
                chars[j] = temp;
            }
            return chars.ArrayToString();
        }
    }
}
