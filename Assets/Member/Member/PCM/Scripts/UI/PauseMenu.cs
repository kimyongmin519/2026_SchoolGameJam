using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using JJK.SceneLoad;
using PCM.UI.Components;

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
        private static PauseMenu openMenu;
        public static bool IsOpen => openMenu != null;

        private UnityEngine.Events.UnityAction togglePause;
        private GameObject shortcutCanvas;
        [SerializeField] private RectTransform collection;
        [SerializeField] private Font boardPreviewFont;
        private const string BoardSnapshotKey = "PCM.WordBoard.Snapshot";
        private static BoardSnapshot latestBoard;
        private RectTransform boardPreview;
        private BoardSnapshot renderedBoard;

        [Serializable]
        private sealed class BoardSnapshot
        {
            public int rows, columns;
            public string[] letters;
            public string condition, word;
            public float power;
            public Vector2Int selectionStart, selectionEnd;
            public Vector2 cellSize;
            public Color lineColor, cellColor, letterColor, selectedColor;
        }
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

        public void Bind(RuntimeUI hud)
        {
            Bind(hud.TogglePause);
            if (hud.pauseIcon && !hud.pauseIcon.isActiveAndEnabled) CreateStandaloneShortcut();
        }

        public void BindBoard(UnityEngine.Events.UnityAction toggle)
        {
            Bind(toggle);
            ApplySavedMixerVolumes();
            CreateStandaloneShortcut();
        }

        private void CreateStandaloneShortcut()
        {
            shortcutCanvas = new GameObject("Settings Shortcut Canvas", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(shortcutCanvas, gameObject.scene);
            var canvas = shortcutCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = GetComponent<Canvas>().sortingOrder - 1;

            var scaler = shortcutCanvas.GetComponent<CanvasScaler>();
            var settingsScaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = settingsScaler.uiScaleMode;
            scaler.referenceResolution = settingsScaler.referenceResolution;
            scaler.screenMatchMode = settingsScaler.screenMatchMode;
            scaler.matchWidthOrHeight = settingsScaler.matchWidthOrHeight;

            var shortcut = new GameObject("Pause", typeof(RectTransform), typeof(HudInk), typeof(Button));
            var rect = (RectTransform)shortcut.transform;
            rect.SetParent(shortcutCanvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-32f, -32f);
            rect.sizeDelta = new Vector2(60f, 60f);

            var ink = shortcut.GetComponent<HudInk>();
            ink.kind = HudInk.Kind.Pause;
            ink.SetVerticesDirty();
            var button = shortcut.GetComponent<Button>();
            button.targetGraphic = ink;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (IsOpen || SceneLoader.IsLoading || Time.timeScale <= 0f) return;
                togglePause();
                if (IsOpen) PlayClickSound();
            });
        }

        private void Bind(UnityEngine.Events.UnityAction toggle)
        {
            togglePause = toggle;
            gameObject.SetActive(false);
            font = boardPreviewFont ? boardPreviewFont : data.font;
            if(!font)
            {
                font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","맑은 고딕","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"},48);
                ownFont=font!=null;
                if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            foreach (var label in GetComponentsInChildren<Text>(true))
                label.font = font;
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
            close.onClick.AddListener(togglePause);
            resume.onClick.AddListener(togglePause);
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
            baseVolumes[0] = Array.ConvertAll(data.music, source => source ? source.volume : 1f);
            baseVolumes[1] = Array.ConvertAll(data.effects, source => source ? source.volume : 1f);
            SyncSavedVolumes();
            for (int i = 0; i < sliders.Length; i++)
            {
                int channel = i;
                sliders[channel].onValueChanged.AddListener(value =>
                {
                    volume[channel] = value;
                    Apply(channel);
                    if (channel > 0) ApplyMixerVolume(channel);
                    Pulse(channel);
                    values[channel].text = Mathf.RoundToInt(100 * value) + "%";
                    PlayerPrefs.SetFloat(Pref + channel, value);
                    PlayerPrefs.Save();
                });
            }
        }

        private void SyncSavedVolumes()
        {
            for (int channel = 0; channel < volume.Length; channel++)
            {
                volume[channel] = Mathf.Clamp01(PlayerPrefs.GetFloat(Pref + channel, 1f));
                Apply(channel);
                sliders[channel].SetValueWithoutNotify(volume[channel]);
                values[channel].text = Mathf.RoundToInt(100 * volume[channel]) + "%";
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
            if (show) openMenu = this;
            else if (openMenu == this) openMenu = null;
            if (shortcutCanvas) shortcutCanvas.SetActive(!show);
            opening?.Kill();
            input.interactable=show;
            if(show)
            {
                if(!gameObject.activeSelf)shutter.sizeDelta=new Vector2(0,1080);
                gameObject.SetActive(true);
                Refresh();
                SyncSavedVolumes();
                ApplySavedMixerVolumes();
                DrawBoardSnapshot();
            }
            input.blocksRaycasts=show;
            if (!show && EventSystem.current && EventSystem.current.currentSelectedGameObject &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
                EventSystem.current.SetSelectedGameObject(null);
            if(!gameObject.activeInHierarchy)return;
            opening=shutter.DOSizeDelta(new Vector2(show ? 1660 : 0,1080),show ? .25f : .2f)
                .SetEase(show ? Ease.OutCubic : Ease.InCubic).SetUpdate(true)
                .OnComplete(()=>{opening=null;if(!show)gameObject.SetActive(false);});
        }

        public static void SaveBoardSnapshot(WordBoard board, WordBoard.Cell? result = null,
            Vector2Int start = default, Vector2Int end = default)
        {
            GDH.BoardDataSO style = board.BoardData;
            var snapshot = new BoardSnapshot
            {
                rows = board.Rows,
                columns = board.Columns,
                letters = new string[board.Rows * board.Columns],
                condition = WordConditionHandler.ConditionString,
                word = result?.Word.text,
                power = result?.Power ?? 0f,
                selectionStart = Vector2Int.Min(start, end),
                selectionEnd = Vector2Int.Max(start, end),
                cellSize = style.CellSize,
                lineColor = style.LineColor,
                cellColor = style.CellColor,
                letterColor = style.LetterColor,
                selectedColor = style.SelectedColor
            };
            for (int row = 0; row < snapshot.rows; row++)
                for (int column = 0; column < snapshot.columns; column++)
                    board.TryGetLetter(row, column, out snapshot.letters[row * snapshot.columns + column]);

            latestBoard = snapshot;
            PlayerPrefs.SetString(BoardSnapshotKey, JsonUtility.ToJson(snapshot));
            PlayerPrefs.Save();
        }

        public static void ClearBoardSnapshot()
        {
            latestBoard = null;
            if (!PlayerPrefs.HasKey(BoardSnapshotKey)) return;

            PlayerPrefs.DeleteKey(BoardSnapshotKey);
            PlayerPrefs.Save();
        }

        private void DrawBoardSnapshot()
        {
            if (!collection) return;
            if (latestBoard == null && PlayerPrefs.HasKey(BoardSnapshotKey))
                latestBoard = JsonUtility.FromJson<BoardSnapshot>(PlayerPrefs.GetString(BoardSnapshotKey));

            BoardSnapshot snapshot = latestBoard;
            if (boardPreview && renderedBoard == snapshot) return;

            renderedBoard = snapshot;
            collection.gameObject.SetActive(false);
            if (boardPreview) Destroy(boardPreview.gameObject);
            Vector2 panel = collection.rect.size;
            boardPreview = PreviewRect(sheet, "Last word board", collection.anchoredPosition, panel);

            if (snapshot == null || string.IsNullOrEmpty(snapshot.word))
            {
                PreviewLabel(boardPreview, "단어를 정하지 못했어요", Vector2.zero,
                    new Vector2(panel.x - 80, 70), 36, Color.black);
                return;
            }

            var topic = PreviewLabel(boardPreview, $"주제  {snapshot.condition}", new Vector2(0, 338),
                new Vector2(panel.x - 80, 76), 34, Color.black);
            topic.resizeTextForBestFit = true;
            topic.resizeTextMinSize = 22;
            topic.resizeTextMaxSize = 34;
            PreviewLabel(boardPreview, $"{snapshot.word}  ·  {snapshot.power:0.##}점", new Vector2(0, -360),
                new Vector2(panel.x - 80, 58), 36, Color.black);
            Vector2 total = new(snapshot.columns * snapshot.cellSize.x, snapshot.rows * snapshot.cellSize.y);
            float scale = Mathf.Min((panel.x - 100) / total.x, 600f / total.y);
            Vector2 cell = snapshot.cellSize * scale;
            Vector2 gridSize = total * scale;
            RectTransform grid = PreviewRect(boardPreview, "Grid", Vector2.zero, gridSize + Vector2.one * 6);
            var lines = grid.gameObject.AddComponent<Image>();
            lines.color = snapshot.lineColor;
            lines.raycastTarget = false;
            int size = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(cell.x, cell.y) * .55f));

            for (int row = 0; row < snapshot.rows; row++)
                for (int column = 0; column < snapshot.columns; column++)
                {
                    bool selected = column >= snapshot.selectionStart.x &&
                        column <= snapshot.selectionEnd.x && row >= snapshot.selectionStart.y &&
                        row <= snapshot.selectionEnd.y;
                    Vector2 position = new((column + .5f) * cell.x - gridSize.x * .5f,
                        gridSize.y * .5f - (row + .5f) * cell.y);
                    var tile = PreviewRect(grid, "Cell", position, cell - Vector2.one * 2);
                    var background = tile.gameObject.AddComponent<Image>();
                    background.color = snapshot.cellColor;
                    background.raycastTarget = false;
                    PreviewLabel(tile, snapshot.letters[row * snapshot.columns + column], Vector2.zero,
                        tile.sizeDelta, size, selected ? snapshot.selectedColor : snapshot.letterColor);
                }
        }
        private static RectTransform PreviewRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Text PreviewLabel(Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var label = PreviewRect(parent, "Label", position, size).gameObject.AddComponent<Text>();
            label.font = boardPreviewFont ? boardPreviewFont : font;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            label.supportRichText = false;
            label.text = value;
            return label;
        }

        void OnDisable()
        {
            if (openMenu == this) openMenu = null;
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
            if (shortcutCanvas) Destroy(shortcutCanvas);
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
            status.text="번호 "+numbers[slot].text+"     /     "+(data.entries[selected].obtained ? "해금 완료" : "미해금");
            detail.alpha=animate ? 0 : 1;
            if(animate)fade=DOTween.To(()=>detail.alpha,v=>detail.alpha=v,1,.15f).SetUpdate(true);
        }

        public string TitleScene => data.titleScene;

        void GoTitle()
        {
            togglePause();
            SceneManager.LoadScene(data.titleScene);
        }
    }
}
