using GDH;
using UnityEngine;
using UnityEngine.UI;
using PCM.UI.Components;
using PCM.UI.Containers;
using UnityEngine.InputSystem;
using DG.Tweening;

namespace PCM.UI
{
    public sealed class RuntimeUI : MonoBehaviour
    {
        [field: SerializeField, UnityEngine.Serialization.FormerlySerializedAs("source")] public VoiceWeapon source { get; set; }
        [field: SerializeField, UnityEngine.Serialization.FormerlySerializedAs("voice")] public VoiceUIContainer voice { get; set; }

        public HudInk radar, pauseIcon;
        public ProgressBarUI health, stamina, experience;
        public Text timer, level;
        public PauseMenu menuView;
        [SerializeField] private HealthModule playerHealth;
        private HealthModule boundHealth;
        private float nextHealthSearch;
        public UnityEngine.Events.UnityEvent<int> cardSelected = new UnityEngine.Events.UnityEvent<int>();
        double elapsed;
        float previousScale;
        int shown=-1;
        Tween levelTween;
        Vector3 levelScale;
        void Awake()
        {
            if (!menuView) menuView = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
            if (menuView) menuView.Bind(this);
            if (health) health.EnableDamageTrail();
            if (level) levelScale = level.transform.localScale;
            elapsed=0;
            SetContacts(null);
            RefreshClock();
        }
        void Start()
        {
            ConnectPlayerHealth();
            if (menuView) menuView.ApplySavedMixerVolumes();
        }

        void OnEnable()
        {
            if (voice) voice.Bind(source ? source : FindAnyObjectByType<VoiceWeapon>());
        }
        void OnDisable()
        {
            BindPlayerHealth(null);
            nextHealthSearch = 0f;
            levelTween?.Kill();
            if (voice) voice.Unbind();
            if(pauseIcon.paused)TogglePause();
        }
        public void SetObtained(int index, bool obtained = true)
        {
            if (menuView) menuView.SetObtained(index, obtained);
        }
        void Update()
        {
            if (!boundHealth && health && Time.unscaledTime >= nextHealthSearch)
                ConnectPlayerHealth();

            var keyboard = Keyboard.current;
            if(Debug.isDebugBuild && level && experience && keyboard!=null && keyboard.f8Key.wasPressedThisFrame &&
                int.TryParse(level.text.Replace("LV.", ""),out int current))
                SetExperience(current+1,experience.progress);
            if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                if ((pauseIcon.paused || Time.timeScale > 0f) && menuView != null)
                    menuView.PlayClickSound();
                TogglePause();
            }
            if (!pauseIcon.paused) elapsed += Time.deltaTime;
            RefreshClock();
        }
        private void ConnectPlayerHealth()
        {
            nextHealthSearch = Time.unscaledTime + 0.25f;
            if (!health) return;
            if (playerHealth)
            {
                BindPlayerHealth(playerHealth);
                return;
            }

            var player = GameObject.FindWithTag("Player");
            if (player && player.TryGetComponent<HealthModule>(out var sourceHealth))
                BindPlayerHealth(sourceHealth);
            else if (player)
                BindPlayerHealth(player.GetComponentInChildren<HealthModule>());
        }

        public void BindPlayerHealth(HealthModule sourceHealth)
        {
            if (boundHealth) boundHealth.OnHealthChanged -= UpdatePlayerHealth;
            boundHealth = sourceHealth;
            if (!boundHealth) return;

            boundHealth.OnHealthChanged += UpdatePlayerHealth;
            UpdatePlayerHealth(boundHealth.CurrentHealth, boundHealth.MaxHealth);
            if (health) health.SetProgress(health.progress, true);
        }

        private void UpdatePlayerHealth(float current, float maximum)
        {
            if (!health) return;
            health.SetProgress(maximum > 0f ? current / maximum : 0f);
            string label = $"{current:0.##}/{maximum:0.##}";
            if (health.normal) health.normal.text = label;
            if (health.inverted) health.inverted.text = label;
        }

        void RefreshClock()
        {
            int t=(int)elapsed;
            if(!timer || t==shown)return;
            shown=t;timer.text=$"{t/60:00}:{t%60:00}";
        }
        public void SetExperience(int value,float fraction)
        {
            if (!level || !experience) return;
            string label = "LV." + value;
            if (Application.isPlaying && isActiveAndEnabled && level.text != label)
            {
                levelTween?.Kill();
                level.transform.localScale = levelScale;
                levelTween = DOTween.Sequence()
                    .Append(level.transform.DOScale(levelScale * 1.10f, .085f).SetEase(Ease.OutSine))
                    .Append(level.transform.DOScale(levelScale, .15f).SetEase(Ease.InOutSine))
                    .OnKill(() => { level.transform.localScale = levelScale; levelTween = null; });
                bool gained = int.TryParse(level.text.Replace("LV.", ""), out int oldLevel) && value > oldLevel;
                experience.SetProgress(gained ? 0 : 1, true);
            }
            level.text=label;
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
            if (!radar) return;
            radar.contacts=normalizedPositions ?? System.Array.Empty<Vector2>();
            radar.SetVerticesDirty();
        }
        public void TogglePause()
        {
            if(!pauseIcon.paused && Time.timeScale==0)return;
            if(!pauseIcon.paused)previousScale=Time.timeScale;
            pauseIcon.paused=!pauseIcon.paused;
            Time.timeScale=pauseIcon.paused?0:previousScale;
            if (menuView) menuView.SetOpen(pauseIcon.paused);
            pauseIcon.SetVerticesDirty();
        }
    }
}
