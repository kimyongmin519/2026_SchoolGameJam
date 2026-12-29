using GGMLib.EventSystem;
using UnityEngine;
using UnityEngine.UI;

namespace KYM.ScreenFeedbackSystem
{
    /// <summary>Owns the pixel vignette overlay independently of the normal Volume profile.</summary>
    [DisallowMultipleComponent]
    public sealed class PPManager : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private Shader _vignetteShader;
        [Header("Player damage")]
        [SerializeField] private Color _damageColor = new Color(1f, 0.03f, 0.03f, 1f);
        [SerializeField, Min(0.01f)] private float _damageDuration = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _damageIntensity = 0.7f;
        [Header("Charged projectile reflection")]
        [SerializeField] private Color _reflectionColor = new Color(0.1f, 1f, 0.2f, 1f);
        [SerializeField, Min(0.01f)] private float _reflectionDuration = 0.28f;
        [SerializeField, Range(0f, 1f)] private float _reflectionIntensity = 0.65f;
        [Header("Pixel vignette")]
        [SerializeField, Min(8)] private int _verticalPixels = 48;
        [SerializeField, Range(0f, 1f)] private float _innerRadius = 0.45f;
        [SerializeField, Range(0.01f, 1f)] private float _softness = 0.5f;
        [SerializeField] private int _sortingOrder = 100;

        private GameEventChannelSO _subscribedChannel;
        private Material _material;
        private GameObject _overlay;
        private RawImage _image;
        private float _elapsed;
        private float _duration;
        private float _intensity;

        private void OnEnable()
        {
            _subscribedChannel = _screenFeedbackChannel;
            if (_subscribedChannel != null)
            {
                _subscribedChannel.AddListener<PlayerDamagedScreenFeedbackRequestedEvent>(HandlePlayerDamaged);
                _subscribedChannel.AddListener<ProjectileReflectedScreenFeedbackRequestedEvent>(HandleProjectileReflected);
            }
        }

        private void HandlePlayerDamaged(PlayerDamagedScreenFeedbackRequestedEvent evt)
        {
            PlayDamageVignette();
        }

        public void PlayDamageVignette()
        {
            PlayVignette(_damageColor, _damageDuration, _damageIntensity);
        }

        private void HandleProjectileReflected(ProjectileReflectedScreenFeedbackRequestedEvent evt)
        {
            PlayReflectionVignette();
        }

        public void PlayReflectionVignette()
        {
            PlayVignette(_reflectionColor, _reflectionDuration, _reflectionIntensity);
        }

        /// <summary>Replays a single envelope, allowing other feedback colors without new overlays.</summary>
        public void PlayVignette(Color color, float duration, float intensity)
        {
            if (!isActiveAndEnabled || duration <= 0f || intensity <= 0f || !EnsureOverlay())
                return;
            _elapsed = 0f;
            _duration = duration;
            _intensity = Mathf.Clamp01(intensity);
            _material.SetColor("_VignetteColor", color);
            ApplyIntensity(_intensity);
            _image.enabled = true;
        }

        private bool EnsureOverlay()
        {
            if (_material != null)
                return true;
            if (_vignetteShader == null || !_vignetteShader.isSupported)
            {
                Debug.LogWarning("Assign a supported pixel vignette shader to PPManager.", this);
                return false;
            }
            _material = new Material(_vignetteShader) { name = "Pixel Vignette (Runtime)" };
            _overlay = new GameObject("Pixel Vignette Overlay", typeof(RectTransform), typeof(Canvas));
            _overlay.transform.SetParent(transform, false);
            Canvas canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _sortingOrder;
            var imageObject = new GameObject("Vignette", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageObject.transform.SetParent(_overlay.transform, false);
            _image = imageObject.GetComponent<RawImage>();
            _image.material = _material;
            _image.raycastTarget = false;
            RectTransform rect = _image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _image.enabled = false;
            return true;
        }

        private void Update()
        {
            if (_image == null || !_image.enabled)
                return;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= _duration)
            {
                StopVignette();
                return;
            }
            float remaining = 1f - _elapsed / _duration;
            ApplyIntensity(_intensity * remaining * remaining);
        }

        private void ApplyIntensity(float intensity)
        {
            _material.SetFloat("_Intensity", intensity);
            _material.SetFloat("_VerticalPixels", Mathf.Max(8, _verticalPixels));
            _material.SetFloat("_InnerRadius", _innerRadius);
            _material.SetFloat("_Softness", Mathf.Max(0.01f, _softness));
        }

        public void StopVignette()
        {
            if (_image != null)
                _image.enabled = false;
            _elapsed = _duration = 0f;
        }

        private void OnDisable()
        {
            if (_subscribedChannel != null)
            {
                _subscribedChannel.RemoveListener<PlayerDamagedScreenFeedbackRequestedEvent>(HandlePlayerDamaged);
                _subscribedChannel.RemoveListener<ProjectileReflectedScreenFeedbackRequestedEvent>(HandleProjectileReflected);
            }
            _subscribedChannel = null;
            StopVignette();
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                if (_material != null)
                    Destroy(_material);
                if (_overlay != null)
                    Destroy(_overlay);
            }
            else
            {
                if (_material != null)
                    DestroyImmediate(_material);
                if (_overlay != null)
                    DestroyImmediate(_overlay);
            }
        }
    }
}
