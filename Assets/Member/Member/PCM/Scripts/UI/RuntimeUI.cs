using UnityEngine;
using UnityEngine.UI;
using PCM.UI.Components;
using PCM.UI.Containers;
using UnityEngine.InputSystem;

namespace PCM.UI
{
    public sealed class RuntimeUI : MonoBehaviour
    {
        [field: SerializeField, UnityEngine.Serialization.FormerlySerializedAs("source")] public VoiceWeapon source { get; set; }
        [field: SerializeField, UnityEngine.Serialization.FormerlySerializedAs("voice")] public VoiceUIContainer voice { get; set; }

        public HudInk radar, pauseIcon;
        public ProgressBarUI health, stamina, experience;
        public Text timer, level;
        double elapsed;
        float previousScale;
        int shown=-1;
        void Awake()
        {
            elapsed=0;
            radar.contacts=System.Array.Empty<Vector2>();
            radar.SetVerticesDirty();
            RefreshClock();
        }
        void OnEnable()
        {
            voice.Bind(source ? source : FindAnyObjectByType<VoiceWeapon>());
        }
        void OnDisable()
        {
            voice.Unbind();
            if(pauseIcon.paused)TogglePause();
        }
        void Update()
        {
            if(Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)TogglePause();
            if (!pauseIcon.paused) elapsed += Time.deltaTime;
            RefreshClock();
        }
        void RefreshClock()
        {
            int t=(int)elapsed;
            if(t==shown)return;
            shown=t;timer.text=$"{t/60:00}:{t%60:00}";
        }
        public void SetExperience(int value,float fraction)
        {
            level.text="LV."+value;
            experience.SetProgress(fraction);
        }
        public void SetContacts(Vector2[] normalizedPositions)
        {
            radar.contacts=normalizedPositions ?? System.Array.Empty<Vector2>();
            radar.SetVerticesDirty();
        }
        public void TogglePause()
        {
            if(!pauseIcon.paused && Time.timeScale==0)return;
            if(!pauseIcon.paused)previousScale=Time.timeScale;
            pauseIcon.paused=!pauseIcon.paused;
            Time.timeScale=pauseIcon.paused?0:previousScale;
            pauseIcon.SetVerticesDirty();
        }
    }
}
