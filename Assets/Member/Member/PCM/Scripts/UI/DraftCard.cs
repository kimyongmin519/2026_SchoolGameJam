using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

namespace PCM.UI
{
    public class DraftCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public enum State { Hidden, Revealing, Idle, Hovered, Pressed, Selected, Exiting }
        public State Current { get; private set; }
        public RectTransform visual, art;
        public CanvasGroup opacity;
        public Text caption, glyph, badge;
        public Image icon, edge;
        public int Index { get; private set; }
        LevelDraft draft;
        LevelDraft.Motion motion;
        Sequence sequence;
        Tween tilt;
        bool inside, armed;
        Vector2 target;
        int order;

        void StopMotion()
        {
            sequence?.Kill();
            tilt?.Kill();
        }

        Sequence Begin(State state)
        {
            StopMotion();
            Current = state;
            return sequence = DOTween.Sequence().SetUpdate(true);
        }

        public void Reveal(LevelDraft owner, int slot, int index, PauseMenu.Entry entry)
        {
            draft = owner;
            motion = owner.motion;
            Index = index;
            order = transform.GetSiblingIndex();
            // A queued draw can reuse the same hit area without a new pointer-enter.
            armed = false;
            caption.transform.localScale = Vector3.one;
            caption.text = entry.name;
            badge.text = entry.obtained ? "COLLECTED" : "NEW";
            icon.sprite = entry.icon;
            icon.enabled = entry.icon;
            glyph.text = entry.icon ? "" : "◆▲●■★◎◇▶"[index%8].ToString();
            visual.anchoredPosition = Vector2.down * motion.drop;
            visual.localScale = Vector3.one * motion.startScale;
            visual.localRotation = Quaternion.Euler(0,0,(slot-1)*motion.roll);
            edge.color = Color.white;
            art.localScale = Vector3.one;
            opacity.alpha = 0;
            float t = motion.reveal;
            Begin(State.Revealing).AppendInterval(slot*motion.stagger)
                .Append(visual.DOAnchorPosY(0,t).SetEase(motion.riseEase))
                .Join(visual.DOLocalRotate(Vector3.zero,t).SetEase(motion.riseEase))
                .Join(DOTween.To(()=>opacity.alpha,v=>opacity.alpha=v,1,t*.72f))
                .Join(visual.DOScale(motion.peak,t*.7f).SetEase(Ease.OutCubic))
                .Insert(slot*motion.stagger+t*.7f,visual.DOScale(1,t*.3f).SetEase(Ease.InOutSine))
                .OnComplete(()=>{ Current=State.Idle; draft.Ready(); });
        }

        public void SetHover(bool active)
        {
            float t = active ? motion.enter : motion.leave;
            if(active) transform.SetAsLastSibling();
            var s = Begin(active ? State.Hovered : State.Idle);
            s.Append(visual.DOAnchorPosY(active ? motion.lift : 0,t).SetEase(motion.hoverEase))
                .Join(visual.DOScale(active ? motion.zoom : 1,t).SetEase(motion.hoverEase))
                .Join(art.DOScale(active ? 1.08f : 1,t))
                .Join(caption.transform.DOScale(active ? 1.04f : 1,t));
            edge.color = active ? Color.black : Color.white;
            if(active) Track();
            else
            {
                transform.SetSiblingIndex(order);
                s.Join(visual.DOLocalRotate(Vector3.zero,t).SetEase(motion.hoverEase));
            }
        }

        void Track()
        {
            tilt?.Kill();
            tilt = visual.DOLocalRotate(new Vector3(-target.y,target.x,0)*motion.angle,motion.follow)
                .SetEase(Ease.OutSine).SetUpdate(true);
        }

        public void OnPointerMove(PointerEventData e)
        {
            var root=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(root,e.position,e.enterEventCamera,out var point))return;
            var uv=Rect.PointToNormalized(root.rect,point);
            target=uv*2-Vector2.one;
            if(Current==State.Hovered && draft.Accepting) Track();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            inside=true;
            OnPointerMove(e);
            if(draft.Accepting && !armed)SetHover(true);
        }

        public void ActivatePointer()
        {
            if(inside)SetHover(true);
        }

        public void OnPointerExit(PointerEventData e)
        {
            inside=false;
            if(draft.Accepting && !armed)SetHover(false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if(!draft.Accepting || e.button!=PointerEventData.InputButton.Left)return;
            armed=true;
            Begin(State.Pressed).Append(visual.DOScale(motion.pressScale,motion.press));
        }

        public void OnPointerUp(PointerEventData e)
        {
            if(!armed || e.button!=PointerEventData.InputButton.Left)return;
            armed=false;
            if(draft.Accepting)SetHover(inside);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left && inside)draft.Choose(this);
        }

        public void Dismiss(bool picked)
        {
            armed=false;
            var s=Begin(picked ? State.Selected : State.Exiting);
            if(picked)
            {
                transform.SetAsLastSibling();
                edge.color=Color.black;
                s.Append(visual.DOScale(motion.pressScale,motion.press))
                    .Join(visual.DOLocalRotate(Vector3.zero,motion.press))
                    .Append(visual.DOScale(motion.highlight,motion.pop).SetEase(Ease.OutBack))
                    .AppendInterval(motion.hold)
                    .AppendCallback(()=>Current=State.Exiting);
            }
            s.Append(visual.DOAnchorPosY(picked ? motion.lift*3 : -motion.drop,motion.exit).SetEase(Ease.InCubic))
                .Join(DOTween.To(()=>opacity.alpha,v=>opacity.alpha=v,0,motion.exit))
                .OnComplete(()=>{
                    Current=State.Hidden;
                    if(picked)draft.Finish(Index);
                });
        }

        void OnDisable()
        {
            StopMotion();
            inside = armed = false;
            target = Vector2.zero;
            Current=State.Hidden;
            if(caption)caption.transform.localScale=Vector3.one;
        }
    }
}
