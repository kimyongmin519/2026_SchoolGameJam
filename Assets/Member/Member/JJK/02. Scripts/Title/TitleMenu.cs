using DG.Tweening;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using JJK.Progress;
using JJK.SceneLoad;
using KYM.CombatSystem;
using PCM.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJK.Title
{
    // 선택한 줄로 색 띠가 따라가는 타이틀 메뉴
    public class TitleMenu : MonoBehaviour
    {
        // 띠 무늬의 도트 하나가 차지하는 UI 크기
        private const float DotSize = 4f;

        [SerializeField] private string gameScene = StageProgress.ProgressScene;
        [SerializeField] private string tutorialScene = StageProgress.TutorialScene;

        [Header("메뉴")]
        [SerializeField] private CanvasGroup menuGroup;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [Tooltip("PCM의 Settings Canvas를 열고 닫는 역할. Esc로도 열고 닫힘")]
        [SerializeField] private RuntimeUI settings;

        [Header("띠")]
        [SerializeField] private RawImage band;
        [SerializeField] private Text titleText;
        [SerializeField, Min(0f)] private float bandMoveDuration = 0.22f;
        [SerializeField] private float bandScrollSpeed = 40f;

        [Header("소리")]
        [SerializeField] private AudioSource sfx;
        [SerializeField] private GameEventChannelSO soundChannel;

        private float _scroll;
        private bool _settingsOpen;

        private void Awake()
        {
            PauseMenu.ClearBoardSnapshot();

            foreach (TitleMenuItem item in GetComponentsInChildren<TitleMenuItem>(true))
                item.Selected += HandleSelected;

            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(settings.TogglePause);
            quitButton.onClick.AddListener(Quit);
            // 웹에서는 게임을 끌 수 없음
            quitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
        }

        private void OnEnable() => soundChannel.AddListener<PlaySoundEvent>(HandlePlaySound);
        private void OnDisable() => soundChannel.RemoveListener<PlaySoundEvent>(HandlePlaySound);

        private void Start() => EventSystem.current.SetSelectedGameObject(startButton.gameObject);

        private void Update()
        {
            if (_settingsOpen != settings.pauseIcon.paused)
                HandleSettingsToggled(!_settingsOpen);

            // 띠의 크기가 변해도 무늬가 늘어나지 않도록 크기에 맞춰 잘라서 보여줌
            _scroll += bandScrollSpeed * Time.unscaledDeltaTime;
            Vector2 dots = new Vector2(band.texture.width, band.texture.height) * DotSize;
            Vector2 size = band.rectTransform.rect.size / dots;
            band.uvRect = new Rect(Mathf.Repeat(_scroll / dots.x, 1f), 0.5f - size.y * 0.5f, size.x, size.y);
        }

        private void OnDestroy()
        {
            band.DOKill();
            titleText.DOKill();
        }

        private void HandleSelected(TitleMenuItem item)
        {
            float y = band.rectTransform.parent.InverseTransformPoint(item.transform.position).y;

            band.DOKill();
            band.rectTransform.DOAnchorPosY(y, bandMoveDuration).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(band);
            band.DOColor(item.BandColor, bandMoveDuration).SetUpdate(true).SetTarget(band);
            titleText.DOKill();
            titleText.DOColor(item.BandColor, bandMoveDuration).SetUpdate(true);
            sfx.PlayOneShot(sfx.clip);
        }

        private void StartGame()
        {
            // 전환되는 동안 Esc로 설정창이 열리지 않게 함
            settings.enabled = false;
            StageProgress.ResetProgress();
            WordWeaponSession.GameOver();
            if (PlayerPrefs.GetInt("Tutorial", 0) == 0)
                SceneLoader.Load(tutorialScene);
            else
                SceneLoader.Load(gameScene);
        }

        private void HandleSettingsToggled(bool open)
        {
            _settingsOpen = open;
            menuGroup.interactable = !open;
            menuGroup.blocksRaycasts = !open;
            if (!open) EventSystem.current.SetSelectedGameObject(settingsButton.gameObject);
        }

        // 타이틀 씬에는 SoundManager가 없으므로 설정창의 클릭음을 대신 재생
        private void HandlePlaySound(PlaySoundEvent evt) => sfx.PlayOneShot(evt.ClipData.audioClip, evt.ClipData.volume);

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
