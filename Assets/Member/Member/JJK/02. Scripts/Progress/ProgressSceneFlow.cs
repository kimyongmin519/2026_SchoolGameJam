using System.Collections;
using JJK.SceneLoad;
using UnityEngine;

namespace JJK.Progress
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ProgressMap))]
    public sealed class ProgressSceneFlow : MonoBehaviour
    {
        private ProgressMap _map;

        private void Awake() => _map = GetComponent<ProgressMap>();

        private void OnEnable() => _map.PresentationFinished += HandlePresentationFinished;

        private void OnDisable()
        {
            _map.PresentationFinished -= HandlePresentationFinished;
            StopAllCoroutines();
        }

        private void HandlePresentationFinished()
        {
            if (StageProgress.HasNextBoss)
                StartCoroutine(EnterWordChoice());
        }

        private IEnumerator EnterWordChoice()
        {
            // 저사양에서도 이전 씬의 열림 연출이 끝난 뒤 다음 전환을 시작한다.
            while (SceneLoader.IsLoading)
                yield return null;

            SceneLoader.Load(StageProgress.WordChoiceScene);
        }
    }
}
