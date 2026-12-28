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
#if UNITY_EDITOR
        [ContextMenu("HUD 테스트/체력 -10")]
        void DamagePreview() => ChangeHealth(-10);

        [ContextMenu("HUD 테스트/체력 +10")]
        void HealPreview() => ChangeHealth(10);

        [ContextMenu("HUD 테스트/레벨 -1")]
        void LevelDownPreview() => ChangeProgress(-1, 0);

        [ContextMenu("HUD 테스트/레벨 +1")]
        void LevelUpPreview() => ChangeProgress(1, 0);

        [ContextMenu("HUD 테스트/경험치 +10%")]
        void GainExperiencePreview() => ChangeProgress(0, 10);

        [ContextMenu("HUD 테스트/경험치 -10%")]
        void LoseExperiencePreview() => ChangeProgress(0, -10);

        void ChangeHealth(int delta)
        {
            if (!health) return;
            int max = 100;
            if (health.normal)
            {
                string text = health.normal.text;
                int slash = text.LastIndexOf('/');
                if (slash >= 0 && int.TryParse(text.Substring(slash + 1), out int limit) && limit > 0)
                    max = limit;
            }
            int hp = Mathf.RoundToInt(health.progress * max);
            RecordPreview(health);
            health.SetValue(Mathf.Clamp(hp + delta, 0, max), max);
        }

        void ChangeProgress(int levels, int percent)
        {
            if (!level || !experience) return;
            if (!int.TryParse(level.text.Replace("LV.", ""), out int current)) current = 1;
            int next = Mathf.Max(1, current + levels);
            float fraction = experience.progress;
            if (percent != 0)
            {
                int points = Mathf.RoundToInt(fraction * 10000) + percent * 100;
                if (points >= 10000) { next++; points -= 10000; }
                else if (points < 0 && next > 1) { next--; points += 10000; }
                fraction = Mathf.Max(0, points) / 10000f;
            }
            RecordPreview(experience);
            SetExperience(next, fraction);
        }

        void RecordPreview(ProgressBarUI bar)
        {
            if (Application.isPlaying) return;
            UnityEditor.Undo.RecordObjects(bar.GetComponentsInChildren<Component>(true), "HUD 테스트");
            if (bar == experience) UnityEditor.Undo.RecordObject(level, "HUD 테스트");
        }
#endif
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
