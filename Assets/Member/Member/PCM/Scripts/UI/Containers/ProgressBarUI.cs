using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace PCM.UI.Containers
{
    [ExecuteAlways]
    public class ProgressBarUI : MonoBehaviour
    {
        public RectTransform mask, content;
        public Text normal, inverted;
        [Range(0,1)] public float progress;
        [Min(0)] public float fillDuration = .18f;
        [Min(0)] public float damageDelay = .12f;
        [Min(0)] public float damageDuration = .30f;
        float trailStartTime;
        float damageFillDuration;
        RectTransform trail, trailContent;
        Tween fillTween, trailTween;

        public void EnableDamageTrail(float foregroundDuration = 0f, float trailHeight = 1f)
        {
            damageFillDuration = Mathf.Max(0f, foregroundDuration);
            if (trail || !mask || !content) return;
            // Copy the existing masked silhouette once, behind both numeric labels.
            trail = Instantiate(mask, transform, false);
            trail.name = "Damage Trail";
            trail.SetSiblingIndex(normal ? normal.transform.GetSiblingIndex() : mask.GetSiblingIndex());
            trailContent = (RectTransform)trail.GetChild(content.GetSiblingIndex());
            Vector3 scale = trailContent.localScale;
            scale.y *= Mathf.Clamp01(trailHeight);
            trailContent.localScale = scale;
            foreach (var graphic in trail.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                if (graphic is Text) graphic.enabled = false;
                else graphic.color = new Color(.44f, .44f, .44f, 1);
            }
            Snap();
        }
        void OnEnable() => Snap();
        void OnDisable()
        {
            fillTween?.Kill();
            trailTween?.Kill();
            fillTween = trailTween = null;
        }
        void OnRectTransformDimensionsChange()
        {
            if (!content) return;
            content.sizeDelta = new Vector2(((RectTransform)transform).rect.width, 0);
            if (trailContent) trailContent.sizeDelta = content.sizeDelta;
        }
        void Snap()
        {
            if (!mask || !content) return;
            OnRectTransformDimensionsChange();
            mask.anchorMax = new Vector2(progress, 1);
            if (trail) trail.anchorMax = mask.anchorMax;
        }
        public void SetProgress(float value) => SetProgress(value, false);

        // Short acceleration, steady travel, then a soft stop. Skip the ramp on a moving hit.
        static float Follow(float t, float ramp)
        {
            const float stop = .22f;
            float speed = 1f / (1f - (ramp + stop) * .5f);
            if (t < ramp) return speed * t * t / (2f * ramp);
            if (t > 1f - stop) return 1f - speed * (1f - t) * (1f - t) / (2f * stop);
            return speed * (t - ramp * .5f);
        }
        public void SetProgress(float value, bool immediate)
        {
            float previous = progress;
            progress = Mathf.Clamp01(value);
            if (!mask || !content) return;
            bool animate = Application.IsPlaying(gameObject) && isActiveAndEnabled && !immediate;
            if (animate && previous == progress) return;
            bool following = trailTween != null;
            fillTween?.Kill();
            trailTween?.Kill();
            fillTween = trailTween = null;
            if (!animate) { Snap(); return; }

            if (trail && progress < previous && progress <= mask.anchorMax.x)
            {
                float start = Mathf.Max(mask.anchorMax.x, trail.anchorMax.x);
                if (damageFillDuration > 0f)
                {
                    fillTween = DOTween.To(() => mask.anchorMax.x,
                        x => mask.anchorMax = new Vector2(x, 1), progress, damageFillDuration)
                        .SetEase(Ease.OutQuad).OnKill(() => fillTween = null);
                }
                else
                {
                    mask.anchorMax = new Vector2(progress, 1);
                }

                trail.anchorMax = new Vector2(start, 1);
                if (!following || damageFillDuration > 0f)
                    trailStartTime = Time.time + Mathf.Max(damageDelay, damageFillDuration);
                float wait = Mathf.Max(0, trailStartTime - Time.time);
                float ramp = following && wait == 0 ? 0 : .14f;
                float seconds = damageDuration * Mathf.Clamp(Mathf.Sqrt((start-progress)/.25f), .55f, 1.5f);
                trailTween = DOTween.To(() => trail.anchorMax.x,
                    x => trail.anchorMax = new Vector2(x, 1), progress, seconds)
                    .SetDelay(wait)
                    .SetEase((time, duration, _, _) => duration > 0 ? Follow(time / duration, ramp) : 1)
                    .OnKill(() => trailTween = null);
                return;
            }
            if (trail) trail.anchorMax = Vector2.up;
            float distance = Mathf.Abs(mask.anchorMax.x - progress);
            fillTween = DOTween.To(() => mask.anchorMax.x,
                x => mask.anchorMax = new Vector2(x, 1), progress, fillDuration * Mathf.Clamp(Mathf.Sqrt(distance * 5), .4f, 1.4f))
                .SetEase(Ease.OutSine).OnKill(() => fillTween = null);
        }
        public void SetValue(int amount,int max)
        {
            SetProgress(max>0?(float)amount/max:0);
            if(normal && inverted)normal.text=inverted.text=amount+"/"+max;
        }
    }
}
