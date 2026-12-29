using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GDH
{
    /// <summary>화면 아래의 안내창.</summary>
    public class TutorialGuideUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text progressText;
        [SerializeField] private Text titleText;
        [SerializeField] private Text descriptionText;
        [Tooltip("할 일과, 잘했는지 틀렸는지를 알려 주는 줄")]
        [SerializeField] private Text taskText;
        [Tooltip("다음으로 넘어가는 방법")]
        [SerializeField] private Text promptText;

        [Header("색")]
        [SerializeField] private Color taskColor = new(1f, 0.617f, 0.016f);
        [SerializeField] private Color goodColor = new(0.45f, 0.9f, 0.4f);
        [SerializeField] private Color badColor = new(1f, 0.45f, 0.4f);
        [Tooltip("틀렸다는 글을 보여 준 뒤 할 일로 되돌아가기까지 걸리는 시간")]
        [SerializeField, Min(0f)] private float badDuration = 3f;

        private string _task;
        private Coroutine _returning;

        public void Show(string progress, TutorialGuideText guide)
        {
            panel.SetActive(true);
            progressText.text = progress;
            titleText.text = guide.Title;
            descriptionText.text = guide.Description;
            promptText.text = "";
            ShowTask(guide.Task);
        }

        public void Hide()
        {
            StopReturning();
            panel.SetActive(false);
        }

        public void ShowTask(string task)
        {
            StopReturning();
            _task = task;
            Write(task, taskColor);
        }

        public void ShowGood(string message)
        {
            StopReturning();
            Write(message, goodColor);
        }

        public void ShowBad(string message, bool keep = false)
        {
            StopReturning();
            Write(message, badColor);
            if (!keep) _returning = StartCoroutine(ReturnToTask());
        }

        public void ShowPrompt(string prompt) => promptText.text = prompt;

        private IEnumerator ReturnToTask()
        {
            yield return new WaitForSeconds(badDuration);
            _returning = null;
            Write(_task, taskColor);
        }

        private void StopReturning()
        {
            if (_returning != null) StopCoroutine(_returning);
            _returning = null;
        }

        private void Write(string message, Color color)
        {
            taskText.text = message;
            taskText.color = color;
        }
    }
}
