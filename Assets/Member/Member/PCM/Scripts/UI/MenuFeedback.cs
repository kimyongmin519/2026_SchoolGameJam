using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace PCM.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public UnityEngine.UI.Outline border;
        public RectTransform underline;
        public bool secondary;
        static readonly Color Ink = new Color32(20,20,20,255);
        static readonly Color Disabled = new Color32(170,170,170,255);
        Button button;
        Text caption;
        Image face;
        bool hover, focus, chosen, titleBand, persistentBand;
        Tween change, press;

        void Awake()
        {
            button = GetComponent<Button>();
            face = button.image;
            caption = GetComponentInChildren<Text>();
        }

        void OnEnable() => Paint(false);
        void OnDisable()
        {
            change?.Kill();
            press?.Kill();
            hover = focus = false;
            transform.localScale = Vector3.one;
        }

        public void UseTitleBand(bool alwaysShow)
        {
            titleBand = true;
            persistentBand = alwaysShow;
        }

        public void Choose(bool value)
        {
            chosen = value;
            if (isActiveAndEnabled) Paint(false);
        }

        void Paint(bool animate)
        {
            change?.Kill();
            bool enabledInput = button.IsInteractable();
            bool hot = enabledInput && (hover || focus);
            if (underline)
            {
                border.enabled = chosen || focus;
                float width = hot ? 1 : .22f;
                if (animate) change = underline.DOScaleX(width,.15f).SetUpdate(true);
                else underline.localScale = new Vector3(width,1,1);
                return;
            }
            bool light = secondary ^ (titleBand ? false : hot);
            Color bg = !enabledInput || light ? Color.white : Ink;
            Color fg = !enabledInput ? Disabled : titleBand && (focus || persistentBand) ? Color.white : light ? Ink : Color.white;
            border.effectColor = enabledInput ? Ink : Disabled;
            if (!animate || !enabledInput)
            {
                face.color = bg;
                caption.color = fg;
                return;
            }
            var start = face.color;
            var text = caption.color;
            change = DOVirtual.Float(0,1,.1f,t=>{
                face.color = Color.Lerp(start,bg,t);
                caption.color = Color.Lerp(text,fg,t);
            }).SetUpdate(true);
        }

        public void OnSelect(BaseEventData e) { focus=true; Paint(true); }
        public void OnDeselect(BaseEventData e) { focus=false; Paint(true); }
        public void OnPointerEnter(PointerEventData e) { hover=true; Paint(true); }
        public void OnPointerExit(PointerEventData e) { hover=false; Paint(true); }
        public void OnPointerDown(PointerEventData e)
        {
            if (!button.IsInteractable() || e.button != PointerEventData.InputButton.Left) return;
            press?.Kill();
            press = transform.DOScale(.96f,.08f).SetUpdate(true);
        }
        public void OnPointerUp(PointerEventData e)
        {
            press?.Kill();
            press = transform.DOScale(1,.08f).SetUpdate(true);
        }
    }
}
