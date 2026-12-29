using GDH;
using JJK.SceneLoad;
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
        [SerializeField] private HudInk healthHearts;
        public ProgressBarUI health, stamina, experience;
        public Text timer, level;
        public PauseMenu menuView;
        [SerializeField] private HealthModule playerHealth;
        private HealthModule boundHealth;
        private DashCooldownUI dashCooldown;
        private PlayerDeathUI deathUI;
        [SerializeField] private InGameTitleStyle titleStyle;
        public InGameTitleStyle TitleStyle => titleStyle;
        private TMPro.TMP_FontAsset resultFont;
        internal TMPro.TMP_FontAsset ResultFont
        {
            get
            {
                if (!resultFont && titleStyle && titleStyle.EmphasisFont)
                    resultFont = TMPro.TMP_FontAsset.CreateFontAsset(titleStyle.EmphasisFont);
                return resultFont;
            }
        }
        public int SurvivalSeconds => (int)elapsed;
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
            var font = ResultFont;
            if (font)
                foreach (var label in GetComponentsInChildren<TMPro.TMP_Text>(true))
                    label.font = font;
            if (health && !healthHearts) health.EnableDamageTrail();
            if (level) levelScale = level.transform.localScale;
            elapsed=0;
            SetContacts(null);
            RefreshClock();
        }
        void Start()
        {
            BindPlayer(PlayerHudModule.Current);
            if (menuView) menuView.ApplySavedMixerVolumes();
        }

        void OnEnable()
        {
            PlayerHudModule.Changed += BindPlayer;
            dashCooldown = GetComponentInChildren<DashCooldownUI>(true);
            deathUI = GetComponentInChildren<PlayerDeathUI>(true);
            BindPlayer(PlayerHudModule.Current);
            if (voice) voice.Bind(source ? source : FindAnyObjectByType<VoiceWeapon>());
        }
        private void OnDestroy()
        {
            if (!resultFont) return;
            foreach (var atlas in resultFont.atlasTextures)
                if (atlas) Destroy(atlas);
            if (resultFont.material) Destroy(resultFont.material);
            Destroy(resultFont);
        }

        void OnDisable()
        {
            PlayerHudModule.Changed -= BindPlayer;
            BindPlayerHealth(null);
            if (dashCooldown) dashCooldown.Bind(null);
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
            var keyboard = Keyboard.current;
            if(Debug.isDebugBuild && level && experience && keyboard!=null && keyboard.f8Key.wasPressedThisFrame &&
                int.TryParse(level.text.Replace("레벨 ", ""),out int current))
                SetExperience(current+1,experience.progress);
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && CanTogglePause)
            {
                if (menuView != null)
                    menuView.PlayClickSound();
                TogglePause();
            }
            if (!pauseIcon.paused && (!boundHealth || !boundHealth.IsDead)) elapsed += Time.deltaTime;
            RefreshClock();
        }
        private void BindPlayer(PlayerHudModule player)
        {
            BindPlayerHealth(player && player.Health ? player.Health : playerHealth);
            if (dashCooldown) dashCooldown.Bind(player ? player.Dash : null);
        }

        public void BindPlayerHealth(HealthModule sourceHealth)
        {
            if (boundHealth) boundHealth.OnHealthChanged -= UpdatePlayerHealth;
            boundHealth = sourceHealth;
            if (deathUI) deathUI.Bind(sourceHealth);
            if (!boundHealth) return;

            boundHealth.OnHealthChanged += UpdatePlayerHealth;
            UpdatePlayerHealth(boundHealth.CurrentHealth, boundHealth.MaxHealth);
            if (health) health.SetProgress(health.progress, true);
        }

        private void UpdatePlayerHealth(float current, float maximum)
        {
            if (healthHearts)
                healthHearts.SetHearts(Mathf.CeilToInt(current), Mathf.CeilToInt(maximum));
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
            string label = "레벨 " + value;
            if (Application.isPlaying && isActiveAndEnabled && level.text != label)
            {
                levelTween?.Kill();
                level.transform.localScale = levelScale;
                levelTween = DOTween.Sequence()
                    .Append(level.transform.DOScale(levelScale * 1.10f, .085f).SetEase(Ease.OutSine))
                    .Append(level.transform.DOScale(levelScale, .15f).SetEase(Ease.InOutSine))
                    .OnKill(() => { level.transform.localScale = levelScale; levelTween = null; });
                bool gained = int.TryParse(level.text.Replace("레벨 ", ""), out int oldLevel) && value > oldLevel;
                experience.SetProgress(gained ? 0 : 1, true);
            }
            level.text=label;
            experience.SetProgress(fraction);
        }
#if UNITY_EDITOR
        [ContextMenu("HUD Test/Health -1")]
        void DamagePreview() => ChangeHealth(-1);

        [ContextMenu("HUD Test/Death (Set HP to 0)")]
        void DeathPreview()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Enter Play Mode to run the death animation.", this);
                return;
            }
            ChangeHealth(int.MinValue);
        }

        [ContextMenu("HUD Test/Health +1")]
        void HealPreview() => ChangeHealth(1);

        [ContextMenu("HUD Test/Level -1")]
        void LevelDownPreview() => ChangeProgress(-1, 0);

        [ContextMenu("HUD Test/Level +1")]
        void LevelUpPreview() => ChangeProgress(1, 0);

        [ContextMenu("HUD Test/Experience +10%")]
        void GainExperiencePreview() => ChangeProgress(0, 10);

        [ContextMenu("HUD Test/Experience -10%")]
        void LoseExperiencePreview() => ChangeProgress(0, -10);

        void ChangeHealth(int delta)
        {
            if (Application.isPlaying)
            {
                if (!boundHealth) BindPlayer(PlayerHudModule.Current);
                if (!deathUI) deathUI = GetComponentInChildren<PlayerDeathUI>(true);

                if (boundHealth)
                {
                    if (deathUI) deathUI.Bind(boundHealth);
                    if (delta < 0)
                    {
                        float damage = delta == int.MinValue ? boundHealth.CurrentHealth : -(float)delta;
                        boundHealth.TakeDamage(damage);
                        if (boundHealth.IsDead && deathUI) deathUI.ShowDeath();
                    }
                    else
                    {
                        boundHealth.Heal(delta);
                    }
                }
                else if (delta == int.MinValue && deathUI)
                {
                    deathUI.Preview();
                }
                else
                {
                    Debug.LogWarning("HUD Test could not find the player's HealthModule.", this);
                }

                if (delta < 0 && !deathUI)
                    Debug.LogWarning("HUD Test could not find Player Death UI under this RuntimeUI.", this);
                return;
            }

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
            if (healthHearts) UnityEditor.Undo.RecordObject(healthHearts, "HUD Test");
            int next = Mathf.Clamp(hp + delta, 0, max);
            UpdatePlayerHealth(next, max);
            if (delta < 0 && next == 0)
                Debug.Log("HUD preview reached 0 HP. Enter Play Mode to see the death screen.", this);
        }

        void ChangeProgress(int levels, int percent)
        {
            if (!level || !experience) return;
            if (!int.TryParse(level.text.Replace("레벨 ", ""), out int current)) current = 1;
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
            UnityEditor.Undo.RecordObjects(bar.GetComponentsInChildren<Component>(true), "HUD Test");
            if (bar == experience) UnityEditor.Undo.RecordObject(level, "HUD Test");
        }
#endif
        public void SetContacts(Vector2[] normalizedPositions)
        {
            if (!radar) return;
            radar.contacts=normalizedPositions ?? System.Array.Empty<Vector2>();
            radar.SetVerticesDirty();
        }
        internal bool CanTogglePause => pauseIcon && (pauseIcon.paused ||
            (menuView && !SceneLoader.IsLoading && Time.timeScale > 0f && (!deathUI || !deathUI.IsShowing)));

        public void TogglePause()
        {
            if (!CanTogglePause) return;
            if(!pauseIcon.paused)previousScale=Time.timeScale;
            pauseIcon.paused=!pauseIcon.paused;
            Time.timeScale=pauseIcon.paused?0:previousScale;
            if (menuView) menuView.SetOpen(pauseIcon.paused);
            pauseIcon.SetVerticesDirty();
        }
    }
}
