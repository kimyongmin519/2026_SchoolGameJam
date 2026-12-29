using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JJK.Title
{
    // 메뉴 한 줄. 마우스를 올리거나 방향키로 고르면 선택됨
    public class TitleMenuItem : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Text label;
        [field: SerializeField, Tooltip("선택했을 때 띠의 색")] public Color BandColor { get; private set; } = Color.gray;

        private static readonly Color Idle = new(0.62f, 0.64f, 0.72f);

        public event Action<TitleMenuItem> Selected;

        private void OnEnable() => Highlight(false, 0f);
        private void OnDisable() => label.DOKill();

        public void OnPointerEnter(PointerEventData eventData)
            => EventSystem.current.SetSelectedGameObject(gameObject);

        public void OnSelect(BaseEventData eventData)
        {
            Highlight(true, 0.12f);
            Selected?.Invoke(this);
        }

        public void OnDeselect(BaseEventData eventData) => Highlight(false, 0.12f);

        private void Highlight(bool on, float duration)
        {
            label.DOKill();
            label.DOColor(on ? Color.white : Idle, duration).SetUpdate(true).SetTarget(label);
            label.rectTransform.DOScale(on ? 1.12f : 1f, duration).SetEase(Ease.OutBack).SetUpdate(true).SetTarget(label);
        }
    }
}
