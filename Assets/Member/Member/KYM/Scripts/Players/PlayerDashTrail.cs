using GGMLib.ModuleSystems;
using UnityEngine;
using UnityEngine.Rendering;

namespace KYM.Players
{
    [DisallowMultipleComponent]
    public sealed class PlayerDashTrail : MonoBehaviour, IModule
    {
        [SerializeField] private Material _material;
        [SerializeField] private SpriteRenderer _sortingSource;
        [SerializeField, Min(0.01f)] private float _lifetime = 0.18f;
        [SerializeField, Min(0.01f)] private float _width = 0.3f;
        [SerializeField] private Color _color = new Color(1f, 1f, 1f, 0.7f);

        private PlayerMovementModule _movement;
        private TrailRenderer _trail;
        private bool _finishPending;

        public void Initialize(ModuleOwner owner)
        {
            Unsubscribe();
            EnsureTrail();
            ClearTrail();
            _movement = owner.GetModule<PlayerMovementModule>();
            if (isActiveAndEnabled)
            {
                Subscribe();
                if (_movement != null && _movement.IsDashing)
                    BeginTrail();
            }
        }

        private void Awake()
        {
            EnsureTrail();
        }

        private void EnsureTrail()
        {
            if (_trail != null)
                return;

            _trail = GetComponent<TrailRenderer>();
            if (_trail == null)
                _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.emitting = false;
            _trail.autodestruct = false;
            _trail.sharedMaterial = _material;
            _trail.time = _lifetime;
            _trail.widthMultiplier = _width;
            _trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            _trail.minVertexDistance = 0.04f;
            _trail.numCapVertices = 2;
            _trail.numCornerVertices = 2;
            _trail.alignment = LineAlignment.View;
            _trail.textureMode = LineTextureMode.Stretch;
            _trail.shadowCastingMode = ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            if (_sortingSource != null)
            {
                _trail.sortingLayerID = _sortingSource.sortingLayerID;
                _trail.sortingOrder = _sortingSource.sortingOrder - 1;
            }

            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(_color, 0f), new GradientColorKey(_color, 1f) },
                new[] { new GradientAlphaKey(_color.a, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = gradient;
            _trail.Clear();
        }

        private void OnEnable()
        {
            EnsureTrail();
            ClearTrail();
            Subscribe();
            if (_movement != null && _movement.IsDashing)
                BeginTrail();
        }

        private void Subscribe()
        {
            if (_movement == null)
                return;
            _movement.DashStarted -= BeginTrail;
            _movement.DashFinished -= FinishTrail;
            _movement.DashStarted += BeginTrail;
            _movement.DashFinished += FinishTrail;
        }

        private void Unsubscribe()
        {
            if (_movement == null)
                return;
            _movement.DashStarted -= BeginTrail;
            _movement.DashFinished -= FinishTrail;
        }

        private void BeginTrail()
        {
            ClearTrail();
            _trail.AddPosition(transform.position);
            _trail.emitting = true;
        }

        private void FinishTrail()
        {
            // DashFinished runs before the last physics step moves the Rigidbody2D.
            _finishPending = true;
        }

        private void LateUpdate()
        {
            if (!_finishPending)
                return;
            _finishPending = false;
            _trail.AddPosition(transform.position);
            _trail.emitting = false;
        }

        private void ClearTrail()
        {
            _finishPending = false;
            if (_trail == null)
                return;
            _trail.emitting = false;
            _trail.Clear();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ClearTrail();
        }
    }
}
