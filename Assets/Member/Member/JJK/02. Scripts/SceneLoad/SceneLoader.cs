using System.Collections;
using DG.Tweening;
using JJK.Progress;
using KYM.AudioSystem;
using PCM.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JJK.SceneLoad
{
    // 사용법: SceneLoader.Load("씬 이름");
    // 씬에 따로 놓을 필요 없음. 처음 부를 때 Resources/SceneLoader 프리팹에서 만들어짐
    public class SceneLoader : MonoBehaviour
    {
        // 씬을 불러온 직후 프레임이 느려도 열리는 연출이 건너뛰어지지 않게 한 프레임 진행량을 제한
        private const float MaxStep = 1f / 30f;

        [SerializeField] private Canvas canvas;
        [SerializeField] private IrisGraphic iris;
        [SerializeField, Min(0.01f)] private float closeDuration = 0.5f;
        [SerializeField, Min(0f), Tooltip("완전히 닫힌 채로 머무는 최소 시간")] private float holdDuration = 0.15f;
        [SerializeField, Min(0.01f)] private float openDuration = 0.5f;

        private static SceneLoader _instance;

        private bool _loading;

        public static bool IsLoading => _instance != null && _instance._loading;

        public static void Load(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"'{sceneName}' 씬을 찾을 수 없습니다. Build Profiles의 씬 목록에 넣어 주세요.");
                return;
            }

            if (_instance == null)
            {
                _instance = Instantiate(Resources.Load<SceneLoader>("SceneLoader"));
                DontDestroyOnLoad(_instance.gameObject);
            }

            // 전환 중에 또 부르면 무시
            if (!_instance._loading)
                _instance.StartCoroutine(_instance.LoadRoutine(sceneName));
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            _loading = true;
            while (PauseMenu.IsOpen)
                yield return null;

            canvas.enabled = true;

            yield return MoveIris(1f, 0f, closeDuration, Ease.InCubic);
            yield return new WaitForSecondsRealtime(holdDuration);
            Time.timeScale = 1f;
            BGMManager bgm = null;
            if (SceneManager.GetActiveScene().path == StageProgress.ProgressScene &&
                sceneName == StageProgress.WordChoiceScene)
            {
                bgm = FindAnyObjectByType<BGMManager>();
                if (bgm != null && bgm.CurrentClip != null)
                {
                    bgm.transform.SetParent(null, true);
                    DontDestroyOnLoad(bgm.gameObject);
                    SceneManager.sceneLoaded += OnWordChoiceLoaded;
                }
            }
            yield return SceneManager.LoadSceneAsync(sceneName);
            yield return MoveIris(0f, 1f, openDuration, Ease.InCubic);

            canvas.enabled = false;
            _loading = false;

            void OnWordChoiceLoaded(Scene scene, LoadSceneMode mode)
            {
                if (scene.path != StageProgress.WordChoiceScene)
                    return;

                SceneManager.sceneLoaded -= OnWordChoiceLoaded;
                // WordChoice의 매니저가 Start에서 같은 곡을 다시 재생하기 전에 정리한다.
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.TryGetComponent<BGMManager>(out var sceneBgm))
                    {
                        sceneBgm.enabled = false;
                        Destroy(sceneBgm.gameObject);
                    }
                }
                SceneManager.MoveGameObjectToScene(bgm.gameObject, scene);
            }
        }

        // 일시정지(timeScale 0) 중에도 움직이도록 unscaled 시간을 사용
        private IEnumerator MoveIris(float from, float to, float duration, Ease ease)
        {
            for (float time = 0f; time < duration; time += Mathf.Min(Time.unscaledDeltaTime, MaxStep))
            {
                iris.Open = Mathf.Lerp(from, to, DOVirtual.EasedValue(0f, 1f, time / duration, ease));
                yield return null;
            }

            iris.Open = to;
        }
    }
}
