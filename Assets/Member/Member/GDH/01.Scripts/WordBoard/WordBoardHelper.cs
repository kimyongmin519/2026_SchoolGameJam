using System;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace GDH
{
    public class WordBoardHelper : MonoBehaviour
    {
        public Action<string> OnTextChange;
        public Action OnBoardStarted;
        public Action OnBoardSelected;
        public Action OnBoardTimeEnded;

        private string _conditionText;

        public async void BoardStart(string conditionText)
        {
            _conditionText = conditionText;
            await BoardStarterAsync();
            OnBoardStarted?.Invoke();
        }
        //public async void TimerStart()
        //{

        //}
        public void HandleTextResult(string word, float power)
        {

        }
        private async Task BoardStarterAsync()
        {
            float time = 2000;
            while (time > 0)
            {
                OnTextChange?.Invoke(GetShuffledString(_conditionText));
                await Task.Delay(50);
                time -= 50;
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
