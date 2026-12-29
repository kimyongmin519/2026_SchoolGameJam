using System.Collections;
using JJK.SceneLoad;
using PCM;
using UnityEngine;

namespace JJK.Progress
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WordBoardTextView))]
    public sealed class WordChoiceSceneFlow : MonoBehaviour
    {
        private WordBoardTextView _view;
        private bool _leaving;

        private void Awake() => _view = GetComponent<WordBoardTextView>();

        private void OnEnable() => _view.RoundFinished += HandleRoundFinished;

        private void OnDisable()
        {
            _view.RoundFinished -= HandleRoundFinished;
            StopAllCoroutines();
        }

        private void HandleRoundFinished(bool selectedWord)
        {
            if (_leaving) return;

            //if (!selectedWord)
            //{
            //    // 단어를 얻지 못하면 새 판을 보여 주고 다시 고른다.
            //    _view.ActivateBoard();
            //    return;
            //}

            _leaving = true;
            StartCoroutine(EnterBoss());
        }

        private IEnumerator EnterBoss()
        {
            while (SceneLoader.IsLoading)
                yield return null;

            string nextScene = StageProgress.CurrentBossScene ?? StageProgress.ProgressScene;
            SceneLoader.Load(nextScene);
        }
    }
}
