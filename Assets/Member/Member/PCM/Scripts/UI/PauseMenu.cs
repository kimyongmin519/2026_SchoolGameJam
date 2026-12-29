using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace PCM.UI
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public Sprite icon;
            public bool obtained;
        }

        [Serializable]
        public class Settings
        {
            public Font font;
            public string titleScene = "Title";
            public AudioSource[] music = Array.Empty<AudioSource>();
            public AudioSource[] effects = Array.Empty<AudioSource>();
            public Entry[] entries = {
                new Entry { name="칼", obtained=true }, new Entry { name="총" },
                new Entry { name="주먹", obtained=true }, new Entry { name="기관총" },
                new Entry { name="소리지르기" }, new Entry { name="메아리" },
                new Entry { name="충격파", obtained=true }, new Entry { name="증폭" }
            };
        }

        const string Pref = "PCM.Audio.";
        static readonly Color White = Color.white;
        static readonly Color[] Colors = {
            new Color32(34,139,211,255), new Color32(235,96,43,255),
            new Color32(160,76,205,255), new Color32(13,154,124,255)
        };
        RuntimeUI owner;
        public Settings data = new Settings();
        Font font;
        public Font MenuFont => font;
        bool ownFont;
        [SerializeField] private GameEventChannelSO soundChannel;
        [SerializeField] private SoundClipSO clickSound;
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] RectTransform sheet;

        public void PlayClickSound()
        {
            if (soundChannel != null && clickSound != null)
                soundChannel.RaiseEvent(SoundEvent.PlaySoundEvent.Init(transform.position, clickSound));
        }

        public void ApplySavedMixerVolumes()
        {
            ApplyMixerVolume(1);
            ApplyMixerVolume(2);
        }

        private void ApplyMixerVolume(int channel)
        {
            if (audioMixer == null) return;
            float level = volume[channel];
            float decibels = level > 0f ? Mathf.Max(-80f, 20f * Mathf.Log10(level)) : -80f;
            audioMixer.SetFloat(channel == 1 ? "BgmVolume" : "SfxVolume", decibels);
        }
        [SerializeField] Text counter, pages;
        [SerializeField] Button prev, next, close, title, resume;
        [SerializeField] Slider[] sliders = new Slider[3];
        [SerializeField] Text[] values = new Text[3], numbers = new Text[12];
        [SerializeField] Image[] icons = new Image[12];
        [SerializeField] Text[] symbols = new Text[12], labels = new Text[12];
        readonly float[][] baseVolumes = new float[2][];
        readonly float[] volume = new float[3];
        [SerializeField] RectTransform shutter;
        [SerializeField] CanvasGroup input, detail;
        [SerializeField] Image preview;
        [SerializeField] Text previewGlyph, itemName, status;
        [SerializeField] MenuFeedback[] cards;
        [SerializeField] RectTransform[] bars;
        private float[] meterHeights;
        Tween opening, fade;
        readonly Tween[] reveals = new Tween[12], pulses = new Tween[3];
        int selected = -1;
        int page;
        bool dirty;

        public void Bind(RuntimeUI hud)
        {
            owner=hud;
            gameObject.SetActive(false);
            font=data.font;
            if(!font)
            {
                font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},48);
                ownFont=font!=null;
                if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            var style = hud.TitleStyle;
            foreach (var label in GetComponentsInChildren<Text>(true))
            {
                label.font = font;
                if (!style || !style.EmphasisFont || label.text != "PAUSED") continue;
                style.ApplyEmphasis(label);
                label.color = Color.Lerp(style.SettingsColor, Color.white, .35f);
            }
            if (style)
            {
                style.StyleButton(resume, style.SettingsColor, alwaysShow: true);
                style.StyleButton(title, style.SettingsColor);
                style.StyleButton(close, style.SettingsColor);
            }
            for(int i=0;i<cards.Length;i++)
            {
                int slot=i;
                cards[i].GetComponent<Button>().onClick.AddListener(()=>SelectCard(slot,true));
            }
            prev.onClick.AddListener(()=>{page--;Refresh();});
            next.onClick.AddListener(()=>{page++;Refresh();});
            close.onClick.AddListener(PlayClickSound);
            resume.onClick.AddListener(PlayClickSound);
            title.onClick.AddListener(PlayClickSound);
            close.onClick.AddListener(owner.TogglePause);
            resume.onClick.AddListener(owner.TogglePause);
            title.onClick.AddListener(GoTitle);
            title.interactable=!string.IsNullOrWhiteSpace(data.titleScene) && Application.CanStreamedLevelBeLoaded(data.titleScene);
            meterHeights = Array.ConvertAll(bars, bar => bar.sizeDelta.y);
            InitVolumes();
        }

        public void SetObtained(int index,bool obtained)
        {
            if(index<0 || index>=data.entries.Length || data.entries[index]==null)return;
            if(data.entries[index].obtained==obtained)return;
            data.entries[index].obtained=obtained;
            if(!isActiveAndEnabled || index/12!=page)return;
            Refresh();
            if(!obtained)return;
            int slot=index%12;
            Graphic art=icons[slot].enabled ? (Graphic)icons[slot] : symbols[slot];
            Color target=art.color;
            art.color=Color.black;
            reveals[slot]=DOVirtual.Float(0,1,.35f,t=>{
                art.color=Color.Lerp(Color.black,target,t);
                if(selected==index)(preview.enabled ? (Graphic)preview : previewGlyph).color=art.color;
            }).SetUpdate(true);
        }

        void InitVolumes()
        {
            for(int i=0;i<3;i++)
            {
                volume[i]=Mathf.Clamp01(PlayerPrefs.GetFloat(Pref+i,i==0 ? AudioListener.volume : 1f));
                if(i>0)
                {
                    var sources=i==1 ? data.music : data.effects;
                    baseVolumes[i-1]=Array.ConvertAll(sources,s=>s ? s.volume : 1f);
                }
                Apply(i);
                int channel=i;
                sliders[i].SetValueWithoutNotify(volume[i]);
                values[i].text=Mathf.RoundToInt(100*volume[i])+"%";
                sliders[i].onValueChanged.AddListener(v=>{
                    volume[channel]=v;
                    Apply(channel);
                    if (channel > 0) ApplyMixerVolume(channel);
                    Pulse(channel);
                    values[channel].text=Mathf.RoundToInt(100*v)+"%";
                    PlayerPrefs.SetFloat(Pref+channel,v);
                    dirty=true;
                });
            }
        }
        void Pulse(int channel)
        {
            pulses[channel]?.Kill();
            pulses[channel]=DOVirtual.Float(0,1,.15f,t=>{
                for(int j=0;j<4;j++)
                {
                    float wave=Mathf.Sin(t*Mathf.PI)*(j%2==0 ? .65f : -.45f);
                    int index = channel * 4 + j;
                    var bar = bars[index];
                    bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, meterHeights[index] * (1f + wave));
                }
            }).SetEase(Ease.Linear).SetUpdate(true);
        }

        void Apply(int i)
        {
            if(i==0){AudioListener.volume=volume[0];return;}
            var sources=i==1 ? data.music : data.effects;
            for(int j=0;j<sources.Length;j++)
                if(sources[j])sources[j].volume=volume[i]*(j<baseVolumes[i-1].Length ? baseVolumes[i-1][j] : 1f);
        }

        public void SetOpen(bool show)
        {
            opening?.Kill();
            input.interactable=show;
            if(show)
            {
                if(!gameObject.activeSelf)shutter.sizeDelta=new Vector2(0,1080);
                gameObject.SetActive(true);
                Refresh();
            }
            else if(dirty){PlayerPrefs.Save();dirty=false;}
            input.blocksRaycasts=show;
            if (owner && owner.TitleStyle && EventSystem.current)
            {
                if (show && resume && resume.IsInteractable())
                    EventSystem.current.SetSelectedGameObject(resume.gameObject);
                else if (!show && EventSystem.current.currentSelectedGameObject &&
                         EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }
            if(!gameObject.activeInHierarchy)return;
            opening=shutter.DOSizeDelta(new Vector2(show ? 1660 : 0,1080),show ? .25f : .2f)
                .SetEase(show ? Ease.OutCubic : Ease.InCubic).SetUpdate(true)
                .OnComplete(()=>{opening=null;if(!show)gameObject.SetActive(false);});
        }

        void OnDisable()
        {
            opening?.Kill();
            fade?.Kill();
            foreach(var tween in reveals)tween?.Kill();
            foreach(var tween in pulses)tween?.Kill();
            if (meterHeights != null)
            {
                for (int i = 0; i < bars.Length; i++)
                    if (bars[i]) bars[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, meterHeights[i]);
            }
        }

        void OnDestroy()
        {
            opening?.Kill();
            if(ownFont && font)Destroy(font);
        }

        public void Refresh()
        {
            int count=data.entries.Length;
            int last=Mathf.Max(0,(count-1)/12);
            page=Mathf.Clamp(page,0,last);
            counter.text=Array.FindAll(data.entries,e=>e!=null && e.obtained).Length+" / "+count;
            pages.text=(page+1)+" / "+(last+1);
            prev.gameObject.SetActive(last>0);
            next.gameObject.SetActive(last>0);
            prev.interactable=page>0;next.interactable=page<last;
            prev.GetComponent<MenuFeedback>().Choose(false);
            next.GetComponent<MenuFeedback>().Choose(false);
            int first=-1;
            string[] glyphs={"◆","▲","●","■","★","◎","◇","▶"};
            for(int i=0;i<12;i++)
            {
                reveals[i]?.Kill();
                int index=page*12+i;
                var item=index<count ? data.entries[index] : null;
                icons[i].transform.parent.gameObject.SetActive(item!=null);
                if(item==null)continue;
                if(first<0)first=i;
                numbers[i].text=(index+1).ToString("00");
                icons[i].sprite=item.icon;
                icons[i].enabled=item.icon!=null;
                icons[i].color=item.obtained ? White : Color.black;
                symbols[i].text=item.icon ? "" : glyphs[index%glyphs.Length];
                symbols[i].color=item.obtained ? Colors[index%Colors.Length] : Color.black;
                labels[i].text=item.obtained ? item.name : "???";
            }
            int slot=selected-page*12;
            SelectCard(slot>=0 && slot<12 && selected<count && data.entries[selected]!=null ? slot : first,false);
        }

        void SelectCard(int slot,bool animate)
        {
            fade?.Kill();
            detail.gameObject.SetActive(slot>=0);
            if(slot<0){selected=-1;return;}
            selected=page*12+slot;
            for(int i=0;i<cards.Length;i++)cards[i].Choose(i==slot);
            preview.sprite=icons[slot].sprite;
            preview.enabled=icons[slot].enabled;
            preview.color=icons[slot].color;
            previewGlyph.text=symbols[slot].text;
            previewGlyph.color=symbols[slot].color;
            itemName.text=labels[slot].text;
            status.text="NO. "+numbers[slot].text+"     /     "+(data.entries[selected].obtained ? "해금 완료" : "미해금");
            detail.alpha=animate ? 0 : 1;
            if(animate)fade=DOTween.To(()=>detail.alpha,v=>detail.alpha=v,1,.15f).SetUpdate(true);
        }

        public string TitleScene => data.titleScene;

        void GoTitle()
        {
            owner.TogglePause();
            SceneManager.LoadScene(data.titleScene);
        }
    }
}
