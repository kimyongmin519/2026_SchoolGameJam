using GGMLib.SoundSystem;
using JJK.BeatZoomSystem;
using KYM.AudioSystem;
using UnityEngine;

namespace KYM.ScreenFeedbackSystem
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BeatZoom))]
    public sealed class BGMBeatZoomBinding : MonoBehaviour
    {
        [SerializeField] private BGMManager _bgmManager;

        private BeatZoom _beatZoom;
        private BGMManager _subscribedManager;

        private void OnEnable()
        {
            _beatZoom = GetComponent<BeatZoom>();
            _subscribedManager = _bgmManager != null
                ? _bgmManager : FindFirstObjectByType<BGMManager>();
            if (_subscribedManager == null)
                return;

            _subscribedManager.TrackChanged += OnTrackChanged;
            OnTrackChanged(_subscribedManager.CurrentClip);
        }

        private void OnTrackChanged(SoundClipSO clip)
        {
            _beatZoom.SetMusic(clip != null ? _subscribedManager.CurrentSource : null);
        }

        private void OnDisable()
        {
            if (_subscribedManager != null)
                _subscribedManager.TrackChanged -= OnTrackChanged;
            _subscribedManager = null;
            if (_beatZoom != null)
                _beatZoom.SetMusic(null);
        }
    }
}
