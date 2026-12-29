using Unity.Cinemachine;
using UnityEngine;

namespace JJK.BeatZoomSystem
{
    // CinemachineCamera에 붙이면 music의 박자마다 화면이 확대됐다가 돌아옴
    [DisallowMultipleComponent]
    public class BeatZoom : CinemachineExtension
    {
        [SerializeField] private AudioSource music;
        [SerializeField, Min(1f)] private float bpm = 119.98f;
        [Tooltip("음악 파일에서 첫 박이 나오는 시간(초). 화면이 소리보다 빠르면 늘리고, 느리면 줄일 것")]
        [SerializeField] private float firstBeatTime = 0.15f;
        [Tooltip("박자에 확대되는 정도. 0.05 = 5%")]
        [SerializeField, Range(0f, 0.3f)] private float zoomAmount = 0.05f;
        [Tooltip("한 박 동안의 확대 모양. 가로 0 = 박자 순간, 1 = 다음 박자 / 세로 1 = 최대 확대")]
        [SerializeField] private AnimationCurve zoomCurve = new(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 0f), new Keyframe(0.88f, 0f), new Keyframe(1f, 1f));

        private float _time;
        private float _zoom;

        public void SetMusic(AudioSource source)
        {
            music = source;
            _time = source != null ? source.time : 0f;
            _zoom = 0f;
        }

        private void Update()
        {
            if (music == null || !music.isPlaying)
            {
                _zoom = 0f;
                return;
            }

            // music.time은 약 20ms 단위로 끊겨서 바뀌므로, 프레임 시간으로 진행하면서 조금씩 맞춰야 부드러움
            _time += Time.unscaledDeltaTime * music.pitch;
            float gap = music.time - _time;
            _time += Mathf.Abs(gap) > 0.1f ? gap : gap * 0.1f;

            float beat = (_time - firstBeatTime) * bpm / 60f;
            _zoom = zoomCurve.Evaluate(Mathf.Repeat(beat, 1f)) * zoomAmount;
        }

        private void OnDisable() => _zoom = 0f;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize) return;

            LensSettings lens = state.Lens;
            lens.OrthographicSize /= 1f + _zoom;
            state.Lens = lens;
        }
    }
}
