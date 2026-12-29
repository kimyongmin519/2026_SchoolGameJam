using JJK.SceneLoad;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace PCM.UI
{
    public sealed class SceneSettings : MonoBehaviour
    {
        [SerializeField] private PauseMenu settingsPrefab;

        private PauseMenu menu;
        private bool isOpen;
        private float previousTimeScale;

        private void Start()
        {
            if (!settingsPrefab) return;

            if (!EventSystem.current)
            {
                var eventSystem = new GameObject("Settings EventSystem", typeof(EventSystem));
                eventSystem.transform.SetParent(transform, false);
                eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            menu = Instantiate(settingsPrefab);
            SceneManager.MoveGameObjectToScene(menu.gameObject, gameObject.scene);
            menu.BindBoard(ToggleSettings);
            menu.ApplySavedMixerVolumes();
        }

        private void Update()
        {
            if (!menu || Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (!isOpen && (SceneLoader.IsLoading || Time.timeScale <= 0f)) return;
            menu.PlayClickSound();
            ToggleSettings();
        }

        private void ToggleSettings()
        {
            if (!isOpen && (SceneLoader.IsLoading || Time.timeScale <= 0f)) return;

            isOpen = !isOpen;
            if (isOpen)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = previousTimeScale;
            }
            menu.SetOpen(isOpen);
        }

        private void OnDisable()
        {
            if (!isOpen) return;

            isOpen = false;
            Time.timeScale = previousTimeScale;
            if (menu) menu.SetOpen(false);
        }

        private void OnDestroy()
        {
            if (menu) Destroy(menu.gameObject);
        }
    }
}
