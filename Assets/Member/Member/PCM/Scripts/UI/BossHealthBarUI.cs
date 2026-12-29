using System.Collections;
using DG.Tweening;
using GDH;
using PCM.UI.Containers;
using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI
{
    [RequireComponent(typeof(ProgressBarUI), typeof(CanvasGroup))]
    public sealed class BossHealthBarUI : MonoBehaviour
    {
        [SerializeField] private Text bossName;
        [SerializeField] private bool showDamage;
        [SerializeField, Min(0f)] private float damageDisplaySeconds = 1.5f;
        [SerializeField, Min(0f)] private float introSeconds;
        [SerializeField, Min(0f)] private float hitFillSeconds = .24f;
        [SerializeField, Min(0f)] private float hitTrailDelay = .33f;
        [SerializeField, Min(0f)] private float hitTrailSeconds = .60f;
        private Tween intro;
        private Coroutine pendingIntro;
        private float targetFill;
        private float previousHealth;
        private float hideDamageAt;
        private Font nameFont;
        private ProgressBarUI bar;
        private CanvasGroup visibility;
        private HealthModule health;

        private void Awake()
        {
            bar = GetComponent<ProgressBarUI>();
            bar.damageDelay = hitTrailDelay;
            bar.damageDuration = hitTrailSeconds;
            bar.EnableDamageTrail(hitFillSeconds, trailHeight: .6f);
            visibility = GetComponent<CanvasGroup>();
            if (showDamage && bossName)
            {
                nameFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 48);
                if (nameFont) bossName.font = nameFont;
            }
        }

        private void OnEnable()
        {
            BossHudModule.Changed += Bind;
            Bind(BossHudModule.Current);
        }

        private void OnDisable()
        {
            BossHudModule.Changed -= Bind;
            Bind(null);
        }

        private void Bind(BossHudModule module)
        {
            if (pendingIntro != null) StopCoroutine(pendingIntro);
            pendingIntro = null;
            intro?.Kill();
            intro = null;
            if (health) health.OnHealthChanged -= UpdateBar;
            health = module ? module.Health : null;
            visibility.alpha = health ? 1f : 0f;
            if (bossName) bossName.text = health ? module.DisplayName : "";
            if (showDamage && bar.normal) bar.normal.text = "";
            if (!health) return;
            previousHealth = health.CurrentHealth;

            health.OnHealthChanged += UpdateBar;
            UpdateBar(health.CurrentHealth, health.MaxHealth);
            if (introSeconds <= 0f)
            {
                bar.SetProgress(targetFill, true);
                return;
            }

            visibility.alpha = 0f;
            bar.SetProgress(0f, true);
            pendingIntro = StartCoroutine(PlayIntroAfterFrame());
        }

        private IEnumerator PlayIntroAfterFrame()
        {
            yield return null;
            pendingIntro = null;
            intro = DOTween.Sequence()
                .Join(visibility.DOFade(1f, introSeconds).SetEase(Ease.OutSine))
                .Join(DOVirtual.Float(0f, 1f, introSeconds,
                    progress => bar.SetProgress(targetFill * progress, true)).SetEase(Ease.OutCubic))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    intro = null;
                    bar.SetProgress(targetFill, true);
                });
        }

        private void UpdateBar(float current, float maximum)
        {
            targetFill = maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
            if (intro == null && pendingIntro == null) bar.SetProgress(targetFill);
            float damage = previousHealth - current;
            previousHealth = current;
            if (showDamage)
            {
                if (damage > 0f && bar.normal)
                {
                    bar.normal.text = damage.ToString("0.##");
                    hideDamageAt = Time.unscaledTime + damageDisplaySeconds;
                }
                return;
            }
            string label = $"{current:0.##}/{maximum:0.##}";
            if (bar.normal) bar.normal.text = label;
            if (bar.inverted) bar.inverted.text = label;
        }

        private void Update()
        {
            if (showDamage && bar.normal && bar.normal.text.Length != 0 &&
                Time.unscaledTime >= hideDamageAt)
                bar.normal.text = "";
        }

        private void OnDestroy()
        {
            if (nameFont) Destroy(nameFont);
        }

    }
}
