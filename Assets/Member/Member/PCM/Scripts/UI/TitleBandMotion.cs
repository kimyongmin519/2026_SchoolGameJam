using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class TitleBandMotion : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private RawImage band;
        [SerializeField] private Button button;
        [SerializeField] private float dotSize;
        [SerializeField] private float speed;
        private float scroll;
        [SerializeField] private bool alwaysShow;
        [SerializeField] private RectTransform caption;
        private Tween scaleTween;

        public void Configure(RawImage image, float pixelsPerDot, float scrollSpeed, Button selection, bool showWithoutSelection)
        {
            band = image;
            dotSize = pixelsPerDot;
            speed = scrollSpeed;
            button = selection;
            alwaysShow = showWithoutSelection;
            if (!button) return;
            band.enabled = alwaysShow;
            var label = button.GetComponentInChildren<Text>(true);
            if (label) caption = label.rectTransform;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button && button.IsInteractable() && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        public void OnSelect(BaseEventData eventData) => AnimateCaption(1.12f);
        public void OnDeselect(BaseEventData eventData) => AnimateCaption(1f);

        private void AnimateCaption(float scale)
        {
            if (!caption) return;
            scaleTween?.Kill();
            scaleTween = caption.DOScale(scale, .12f).SetEase(Ease.OutBack).SetUpdate(true);
        }

        private void OnDisable()
        {
            scaleTween?.Kill();
            scaleTween = null;
            if (caption) caption.localScale = Vector3.one;
            if (band && button) band.enabled = alwaysShow;
        }

        private void Update()
        {
            if (!band) return;
            if (button && !alwaysShow)
            {
                band.enabled = button.IsInteractable() && EventSystem.current &&
                    EventSystem.current.currentSelectedGameObject == button.gameObject;
            }
            if (!band.enabled) return;

            // Same dot scale, centered crop and unscaled UV scroll as the title menu.
            Vector2 dots = new Vector2(band.texture.width, band.texture.height) * dotSize;
            scroll = Mathf.Repeat(scroll + speed * Time.unscaledDeltaTime, dots.x);
            Vector2 size = band.rectTransform.rect.size / dots;
            band.uvRect = new Rect(scroll / dots.x, .5f - size.y * .5f, size.x, size.y);
        }
    }
}
