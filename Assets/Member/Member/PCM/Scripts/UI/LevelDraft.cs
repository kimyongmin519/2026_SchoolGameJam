using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

namespace PCM.UI
{
    public sealed class LevelDraft : MonoBehaviour
    {
        [System.Serializable]
        public class Motion
        {
            [Header("Reveal")]
            public float drop=100, startScale=.75f, peak=1.05f, roll=7;
            [Min(.01f)] public float reveal=.4f, stagger=.1f, shadeTime=.24f;
            public Ease riseEase=Ease.OutCubic;
            [Header("Hover")]
            public float lift=20, zoom=1.09f, angle=10;
            [Min(.01f)] public float enter=.15f, leave=.2f, follow=.12f;
            public Ease hoverEase=Ease.OutCubic;
            [Header("Selection")]
            public float pressScale=.96f, highlight=1.13f;
            [Min(.01f)] public float press=.075f, pop=.17f, hold=.12f, exit=.23f;
        }

        public Motion motion=new Motion();
        public DraftCard[] cards;
        public CanvasGroup backdrop;
        public Text heading;
        public bool Accepting { get; private set; }
        readonly List<int> pool=new List<int>();
        readonly Queue<int> pending=new Queue<int>();
        RuntimeUI hud;
        PauseMenu menu;
        float savedScale;
        bool running, bound;
        int remaining, count;
        Tween dim;
        public bool Running => running;

        public void Bind(RuntimeUI owner, PauseMenu settings)
        {
            hud=owner;
            menu=settings;
            foreach(var t in GetComponentsInChildren<Text>(true)) t.font=menu.MenuFont;
            bound=true;
            gameObject.SetActive(false);
        }

        public void QueueLevels(int from,int to)
        {
            if(!bound)return;
            for(int n=from;n<to;n++)pending.Enqueue(n+1);
            TryOpen();
        }

        public void TryOpen()
        {
            if(running || pending.Count==0 || Time.timeScale<=0 || !hud.isActiveAndEnabled)return;
            savedScale=Time.timeScale;
            running=true;
            Time.timeScale=0;
            gameObject.SetActive(true);
            Draw();
        }

        void Draw()
        {
            var entries=menu.data.entries;
            pool.Clear();
            for(int i=0;i<entries.Length;i++)
                if(entries[i]!=null && !entries[i].obtained)pool.Add(i);
            if(pool.Count<cards.Length)
                for(int i=0;i<entries.Length;i++)
                    if(entries[i]!=null && entries[i].obtained)pool.Add(i);
            count=Mathf.Min(pool.Count,cards.Length);
            if(count==0){Cancel();return;}
            heading.text="LV. "+pending.Dequeue().ToString("00")+"     /     하나를 선택하세요";
            remaining=count;
            Accepting=false;
            dim?.Kill();
            backdrop.alpha=0;
            dim=DOTween.To(()=>backdrop.alpha,v=>backdrop.alpha=v,1,motion.shadeTime).SetUpdate(true);
            for(int i=0;i<cards.Length;i++)
            {
                cards[i].transform.SetSiblingIndex(i);
                cards[i].gameObject.SetActive(i<count);
            }
            for(int i=0;i<count;i++)
            {
                int k=Random.Range(0,pool.Count);
                int index=pool[k];
                pool.RemoveAt(k);
                var root=(RectTransform)cards[i].transform;
                root.anchoredPosition=new Vector2((i-(count-1)*.5f)*490,0);
                cards[i].Reveal(this,i,index,entries[index]);
            }
        }

        internal void Ready()
        {
            if(--remaining!=0)return;
            Accepting=true;
            for(int i=0;i<count;i++)cards[i].ActivatePointer();
        }

        internal void Choose(DraftCard card)
        {
            if(!Accepting)return;
            Accepting=false;
            for(int i=0;i<count;i++)cards[i].Dismiss(cards[i]==card);
            dim?.Kill();
            dim=DOTween.To(()=>backdrop.alpha,v=>backdrop.alpha=v,0,motion.exit)
                .SetDelay(motion.press+motion.pop+motion.hold).SetUpdate(true);
        }

        internal void Finish(int index)
        {
            if(!running)return;
            hud.SetObtained(index);
            if(pending.Count==0)Cancel();
            else Draw();
            hud.cardSelected.Invoke(index);
        }

        public void Cancel()
        {
            pending.Clear();
            if(!running)return;
            running=Accepting=false;
            Time.timeScale=savedScale;
            gameObject.SetActive(false);
        }

        void OnDisable()
        {
            dim?.Kill();
            if(running)Cancel();
        }
    }
}
