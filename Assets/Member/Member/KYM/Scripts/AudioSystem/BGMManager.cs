using System;
using System.Collections.Generic;
using GGMLib.EventSystem;
using GGMLib.SoundSystem;
using UnityEngine;
using UnityEngine.Audio;

namespace KYM.AudioSystem
{
    [DisallowMultipleComponent]
    public class BGMManager : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public float Gain;
            public float StartGain;
            public float TargetGain;
            public float Volume = 1f;
        }

        [SerializeField] private GameEventChannelSO _bgmChannel;
        [SerializeField] private AudioMixerGroup _outputGroup;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.7f;
        [SerializeField, Min(0f)] private float _defaultBlendDuration = 1.5f;
        [SerializeField] private AnimationCurve _blendCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private bool _useUnscaledTime = true;
        [SerializeField] private SoundClipSO _initialClip;

        private readonly List<Voice> _voices = new List<Voice>();
        private GameEventChannelSO _subscribedChannel;
        private Voice _currentVoice;
        private float _blendElapsed;
        private float _blendDuration;
        private float _appliedVolume = -1f;
        public SoundClipSO CurrentClip { get; private set; }
        public bool IsBlending { get; private set; }
        public bool IsPaused { get; private set; }
        public float Volume => _volume;
        public AudioSource CurrentSource => _currentVoice?.Source;
        public event Action<SoundClipSO> TrackChanged;

        private void OnEnable()
        {
            _subscribedChannel = _bgmChannel;
            if (_subscribedChannel == null)
                return;
            _subscribedChannel.AddListener<PlayBGMEvent>(OnPlayRequested);
            _subscribedChannel.AddListener<StopBGMEvent>(OnStopRequested);
        }

        private void Start()
        {
            if (_initialClip != null && CurrentClip == null)
                PlayBGM(_initialClip);
        }

        private void OnPlayRequested(PlayBGMEvent evt) => PlayBGM(evt.Clip, evt.BlendDuration);
        private void OnStopRequested(StopBGMEvent evt) => StopBGM(evt.BlendDuration);

        /// <summary>Negative duration uses the default; zero switches immediately. The same SoundClipSO resumes without restarting.</summary>
        public void PlayBGM(SoundClipSO clip, float blendDuration = -1f)
        {
            if (!isActiveAndEnabled || clip == null || clip.audioClip == null)
                return;
            AudioClip audioClip = clip.audioClip;
            Voice selected = null;
            foreach (Voice voice in _voices)
                if (voice.Source != null && voice.Source.clip == audioClip)
                {
                    selected = voice;
                    break;
                }
            if (selected == _currentVoice && selected != null && (IsBlending || selected.Source.isPlaying || IsPaused || selected.Source.loop))
            {
                selected.Volume = Mathf.Max(0f, clip.volume);
                selected.Source.loop = clip.loop;
                selected.Source.pitch = clip.pitch;
                ApplyVolume(selected);
                return;
            }
            if (selected == null)
            {
                selected = GetFreeVoice();
                selected.Source.clip = audioClip;
                selected.Gain = 0f;
            }
            selected.Volume = Mathf.Max(0f, clip.volume);
            selected.Source.loop = clip.loop;
            selected.Source.pitch = clip.pitch;
            selected.Source.outputAudioMixerGroup = _outputGroup;
            ApplyVolume(selected);
            if (!selected.Source.isPlaying && !IsPaused)
                selected.Source.Play();
            else if (IsPaused && selected.Source.timeSamples == 0)
            {
                selected.Source.Play();
                selected.Source.Pause();
            }
            bool changed = CurrentClip != clip;
            _currentVoice = selected;
            CurrentClip = clip;
            BeginBlend(selected, blendDuration);
            if (changed)
                TrackChanged?.Invoke(clip);
        }

        public void StopBGM(float blendDuration = -1f)
        {
            bool changed = CurrentClip != null;
            bool wasPaused = IsPaused;
            IsPaused = false;
            CurrentClip = null;
            _currentVoice = null;
            BeginBlend(null, wasPaused ? 0f : blendDuration);
            if (changed)
                TrackChanged?.Invoke(null);
        }

        public void SetVolume(float volume)
        {
            _volume = Mathf.Clamp01(volume);
            _appliedVolume = _volume;
            foreach (Voice voice in _voices)
                ApplyVolume(voice);
        }

        public void PauseBGM()
        {
            if (IsPaused)
                return;
            IsPaused = true;
            foreach (Voice voice in _voices)
                if (voice.Source != null && voice.Source.clip != null)
                    voice.Source.Pause();
        }

        public void ResumeBGM()
        {
            if (!IsPaused)
                return;
            IsPaused = false;
            foreach (Voice voice in _voices)
                if (voice.Source != null && voice.Source.clip != null)
                    voice.Source.UnPause();
        }

        private Voice GetFreeVoice()
        {
            foreach (Voice voice in _voices)
                if (voice.Source != null && voice.Source.clip == null)
                    return voice;
            var child = new GameObject("BGM Voice " + (_voices.Count + 1));
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            var created = new Voice { Source = source };
            _voices.Add(created);
            return created;
        }

        private void BeginBlend(Voice selected, float duration)
        {
            _blendElapsed = 0f;
            _blendDuration = duration < 0f ? _defaultBlendDuration : duration;
            IsBlending = true;
            foreach (Voice voice in _voices)
            {
                voice.StartGain = voice.Gain;
                voice.TargetGain = voice == selected ? 1f : 0f;
                if (voice != selected && voice.Gain <= 0f)
                    Release(voice);
            }
            if (_blendDuration <= 0f)
                TickBlend(0f);
        }

        private void Update()
        {
            if (!Mathf.Approximately(_appliedVolume, _volume))
                SetVolume(_volume);
            TickBlend(_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        private void TickBlend(float deltaTime)
        {
            if (!IsBlending || IsPaused)
                return;
            _blendElapsed += Mathf.Max(0f, deltaTime);
            float time = _blendDuration <= 0f ? 1f : Mathf.Clamp01(_blendElapsed / _blendDuration);
            float progress = time <= 0f ? 0f : time >= 1f ? 1f :
                Mathf.Clamp01(_blendCurve != null ? _blendCurve.Evaluate(time) : time);
            foreach (Voice voice in _voices)
            {
                voice.Gain = Mathf.Lerp(voice.StartGain, voice.TargetGain, progress);
                ApplyVolume(voice);
                if (time >= 1f && voice.TargetGain <= 0f)
                    Release(voice);
            }
            if (time >= 1f)
                IsBlending = false;
        }

        private void ApplyVolume(Voice voice)
        {
            if (voice.Source != null)
                voice.Source.volume = Mathf.Clamp01(voice.Gain * voice.Volume * _volume);
        }

        private static void Release(Voice voice)
        {
            if (voice.Source != null)
            {
                voice.Source.Stop();
                voice.Source.clip = null;
                voice.Source.volume = 0f;
            }
            voice.Gain = voice.StartGain = voice.TargetGain = 0f;
        }

        private void OnDisable()
        {
            if (_subscribedChannel != null)
            {
                _subscribedChannel.RemoveListener<PlayBGMEvent>(OnPlayRequested);
                _subscribedChannel.RemoveListener<StopBGMEvent>(OnStopRequested);
                _subscribedChannel = null;
            }
            foreach (Voice voice in _voices)
                Release(voice);
            _currentVoice = null;
            CurrentClip = null;
            IsBlending = IsPaused = false;
        }
    }
}
