using System.Globalization;
using DG.Tweening;
using GGMLib.ObjectPool.Runtime;
using TMPro;
using UnityEngine;

namespace KYM.CombatSystem
{
    public sealed class FloatingDamageText : MonoBehaviour, IPoolable
    {
        [SerializeField] private TextMeshPro _label;
        [SerializeField] private SpriteRenderer _impact;
        private Sequence _sequence;

        public PoolItemSO PoolItem { get; set; }
        public GameObject GameObject => gameObject;

        internal void SetVisuals(TextMeshPro label, SpriteRenderer impact)
        {
            _label = label;
            _impact = impact;
        }

        public void ResetItem()
        {
            _sequence?.Kill();
            _sequence = null;
        }

        internal void Play(Pool pool, DamageTextStyle style, Vector3 hitPoint, Vector2 hitNormal, float damage)
        {
            Vector2 spread = style._randomPositionRange;
            Vector2 offset = style._spawnOffset + new Vector2(
                Random.Range(-Mathf.Abs(spread.x), Mathf.Abs(spread.x)),
                Random.Range(-Mathf.Abs(spread.y), Mathf.Abs(spread.y)));
            Vector3 start = hitPoint + (Vector3)offset;
            Vector2 outward = hitNormal.sqrMagnitude > .0001f ? hitNormal.normalized : Vector2.up;
            Vector3 popped = start + (Vector3)(outward * style._normalPopDistance);
            transform.SetPositionAndRotation(start,
                Quaternion.Euler(0f, 0f, -5f + Random.Range(-style._randomRotationRange, style._randomRotationRange)));
            transform.localScale = Vector3.one * .5f;
            _label.text = damage.ToString(damage < .01f ? "0.####" : "0.##", CultureInfo.InvariantCulture);
            _label.color = style._textColor;

            if (_impact)
            {
                _impact.color = Color.white;
                _impact.transform.localScale = Vector3.one * style._impactScale * .7f;
            }

            float duration = Mathf.Max(.01f, style._duration);
            float step = duration * (.08f / .65f);
            float riseStart = duration * (.30f / .65f);
            float riseTime = duration - riseStart;
            var motion = DOTween.To(() => 0f, fraction =>
            {
                float curve = style._animationCurve?.Evaluate(fraction) ?? fraction;
                transform.position = popped + Vector3.up * (curve * style._riseDistance);
                _label.alpha = style._textColor.a * (1f - Mathf.Clamp01(curve));
            }, 1f, riseTime).SetEase(Ease.Linear);

            _sequence = DOTween.Sequence()
                .Append(transform.DOScale(style._popScale, step).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(1f, step).SetEase(Ease.OutCubic))
                .Insert(0f, transform.DOMove(popped, step * 2f).SetEase(Ease.OutCubic))
                .Insert(riseStart, motion)
                .SetUpdate(true)
                .SetLink(gameObject);
            if (_impact)
            {
                _sequence.Insert(0f, _impact.transform.DOScale(style._impactScale, step).SetEase(Ease.OutQuad));
                _sequence.Insert(step, _impact.DOFade(0f, step).SetEase(Ease.OutQuad));
            }
            _sequence.OnComplete(() =>
            {
                _sequence = null;
                pool.Push(this);
            });
        }

        private void OnDisable() => ResetItem();
    }
}
