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

        private string _conditionText;
        private Coroutine _timer;

        public float RemainingTime { get; private set; }

        public async void BoardStart(string conditionText)
        {
            _conditionText = conditionText;
            await BoardStarterAsync();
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
            OnBoardSelected?.Invoke();
        }
        private IEnumerator RunTimer()
        {
            for (RemainingTime = timeLimit; RemainingTime > 0f; RemainingTime -= Time.deltaTime)
            {
                OnTimeChanged?.Invoke(RemainingTime);
                yield return null;
            }

            RemainingTime = 0f;
            OnTimeChanged?.Invoke(RemainingTime);
            _timer = null;
            OnBoardTimeEnded?.Invoke();
        }
        private async Task BoardStarterAsync()
        {
            float time = UnityEngine.Random.Range(25, 151) * 20;
            while (time > 0)
            {
                OnTextChange?.Invoke(GetShuffledString(_conditionText));
                await Task.Delay(20);
                time -= 20;
            }
            OnTextChange?.Invoke(_conditionText);
        }
        private string GetShuffledString(string original)
        {
            char[] chars = original.ToCharArray();
            for (int i = chars.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                char temp = chars[i];
                chars[i] = chars[j];
                chars[j] = temp;
            }
            return chars.ArrayToString();
        }
    }
}
