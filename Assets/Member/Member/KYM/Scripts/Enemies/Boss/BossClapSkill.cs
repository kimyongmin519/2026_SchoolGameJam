using System.Collections.Generic;
using GDH;
using GGMLib.EventSystem;
using GGMLib.ModuleSystems;
using GGMLib.ObjectPool.Runtime;
using GGMLib.SoundSystem;
using KYM.CombatSystem;
using KYM.EffectSystem;
using KYM.ScreenFeedbackSystem;
using UnityEngine;
using BossActor = Member.Member.KYM.Scripts.Enemies.Boss.Boss;

namespace KYM.Enemies.Bosses
{
    public class BossClapSkill : BossSkill
    {
        [Header("보스 / 팔")]
        [SerializeField] private string _bodyAnimationState = "Idle2";
        [SerializeField] private SpriteRenderer _leftShortArm;
        [SerializeField] private SpriteRenderer _rightShortArm;
        [SerializeField] private Sprite _leftLongArmSprite;
        [SerializeField] private Sprite _rightLongArmSprite;
        [Tooltip("왼쪽 화면 밖에서 들어오는 박수 팔입니다. 손바닥이 오른쪽 끝인 스프라이트를 지정합니다.")]
        [SerializeField] private Sprite _leftClapSprite;
        [Tooltip("오른쪽 화면 밖에서 들어오는 박수 팔입니다. 손바닥이 왼쪽 끝인 스프라이트를 지정합니다.")]
        [SerializeField] private Sprite _rightClapSprite;
        [SerializeField, Min(0.01f)] private float _armWorldScale = 2.5f;
        [SerializeField] private Material _armMaterial;
        [SerializeField, Range(0, 8)] private int _outlinePixels = 3;
        [SerializeField] private string _longArmSortingLayer = "Boss";
        [SerializeField] private int _longArmSortingOrder = -1;
        [SerializeField] private string _clapSortingLayer = "Effect";
        [SerializeField] private int _clapSortingOrder = 10;
        [SerializeField] private Camera _arenaCamera;
        [SerializeField, Min(0f)] private float _offscreenMargin = 1f;

        [Header("패턴 시간")]
        [SerializeField, Min(0.01f)] private float _extensionDuration = 1f;
        [SerializeField, Min(0f)] private float _waitDuration = 0.5f;
        [SerializeField, Min(0f)] private float _warningDuration = 0.5f;
        [SerializeField, Min(0.01f)] private float _closingDuration = 0.2f;
        [SerializeField, Min(0f)] private float _holdDuration = 0.3f;
        [SerializeField, Min(0.01f)] private float _retractionDuration = 0.5f;
        [SerializeField] private AnimationCurve _extensionEasing = new AnimationCurve(
            new Keyframe(0f, 0f, 3f, 3f), new Keyframe(1f, 1f, 0f, 0f));
        [SerializeField] private AnimationCurve _closingEasing = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve _retractionEasing = new AnimationCurve(
            new Keyframe(0f, 0f, 3f, 3f), new Keyframe(1f, 1f, 0f, 0f));

        [Header("가로 띠 피해")]
        [SerializeField, Min(0.01f)] private float _bandHeight = 2f;
        [SerializeField, Min(0f)] private float _damage = 1f;
        [SerializeField, Min(0f)] private float _knockback = 5f;
        [SerializeField, Min(0f)] private float _damagingHoldDuration = 0.05f;
        [SerializeField] private LayerMask _damageLayers = 1 << 7;
        [SerializeField] private bool _hitTriggers = true;

        [Header("박수 연출")]
        [SerializeField] private GameEventChannelSO _soundChannel;
        [SerializeField] private SoundClipSO _clapSound;
        [SerializeField] private GameEventChannelSO _screenFeedbackChannel;
        [SerializeField] private CameraShakeSettings _impactShake = new CameraShakeSettings
        {
            Duration = 0.1f,
            PositionAmplitude = new Vector2(0.15f, 0.15f),
            RotationAmplitude = 1.5f,
            Frequency = 30f,
            UseUnscaledTime = false
        };
        [SerializeField] private GameEventChannelSO _effectChannel;
        [SerializeField] private PoolItemSO _impactEffect;

        private readonly List<Collider2D> _clapOverlaps = new List<Collider2D>();
        private readonly HashSet<IDamagable> _clapSuccessfulHits = new HashSet<IDamagable>();
        private readonly Vector2[] _clapWarningEnd = new Vector2[1];
        private BossClapTimeline _clapTimeline;
        private double _clapSeconds;
        private Rect _clapArena;
        private Rect _clapBand;
        private Vector2 _clapLeftCut;
        private Vector2 _clapRightCut;
        private Vector2 _clapLeftRestHand;
        private Vector2 _clapRightRestHand;
        private float _clapLeftOffscreen;
        private float _clapRightOffscreen;
        private float _clapLeftLongOffscreen;
        private float _clapRightLongOffscreen;
        private float _clapLockedX;
        private float _clapLockedY;
        private float _clapWorldZ;
        private bool _clapTargetLocked;
        private bool _clapImpactSent;
        private bool _clapStateSaved;
        private bool _clapLeftWasEnabled;
        private bool _clapRightWasEnabled;
        private bool _clapFloatWasSuspended;
        private BossFloatMotion _clapFloatMotion;
        private BossRenderer _clapBodyRenderer;
        private bool _clapPhaseShakeWasSuspended;
        private AttackRangeIndicatorModule _clapIndicator;
        private BossClapArmVisual _clapLeftLongVisual;
        private BossClapArmVisual _clapRightLongVisual;
        private BossClapArmVisual _clapLeftIncomingVisual;
        private BossClapArmVisual _clapRightIncomingVisual;

        public BossClapStage CurrentStage => _clapTimeline == null
            ? BossClapStage.Finished : _clapTimeline.GetStage(_clapSeconds);
        protected override float WindupDuration => 0f;
        protected override float ActiveDuration => float.PositiveInfinity;
        protected override bool IsTargetInRange(BossActor boss) => true;

        protected override bool CanExecute(BossActor boss) => boss.Phases != null &&
            boss.Phases.CurrentPhase >= 2 && boss.GetModule<BossArenaModule>() != null &&
            boss.GetModule<AttackRangeIndicatorModule>() != null && boss.GetModule<BossRenderer>() != null &&
            _leftShortArm != null && _rightShortArm != null &&
            _leftShortArm.sprite != null && _rightShortArm.sprite != null &&
            _leftLongArmSprite != null && _rightLongArmSprite != null &&
            _leftClapSprite != null && _rightClapSprite != null && _armMaterial != null;

        protected override void OnStarted()
        {
            _clapTimeline = new BossClapTimeline(_extensionDuration, _waitDuration, _warningDuration,
                _closingDuration, _holdDuration, _retractionDuration, _damagingHoldDuration);
            _clapSeconds = 0d;
            _clapTargetLocked = false;
            _clapImpactSent = false;
            _clapSuccessfulHits.Clear();
            _clapArena = Owner.GetModule<BossArenaModule>().Area;
            _clapWorldZ = Owner.transform.position.z;
            _clapIndicator = Owner.GetModule<AttackRangeIndicatorModule>();
            _clapLeftWasEnabled = _leftShortArm.enabled;
            _clapRightWasEnabled = _rightShortArm.enabled;
            _clapFloatMotion = Owner.GetComponent<BossFloatMotion>();
            _clapFloatWasSuspended = _clapFloatMotion != null && _clapFloatMotion.IsSuspended;
            _clapBodyRenderer = Owner.GetModule<BossRenderer>();
            _clapPhaseShakeWasSuspended = _clapBodyRenderer.IsPhaseShakeSuspended;
            _clapStateSaved = true;
            if (_clapFloatMotion != null)
                _clapFloatMotion.IsSuspended = true;
            _clapBodyRenderer.IsPhaseShakeSuspended = true;
            StopBody();
            _clapBodyRenderer.Play(_bodyAnimationState);
            _clapLeftCut = SpriteEdge(_leftShortArm, true);
            _clapRightCut = SpriteEdge(_rightShortArm, false);
            _clapLeftRestHand = SpriteEdge(_leftShortArm, false);
            _clapRightRestHand = SpriteEdge(_rightShortArm, true);
            GetOffscreenBounds();
            _leftShortArm.enabled = false;
            _rightShortArm.enabled = false;
            _clapLeftLongVisual = CreateArm(_leftLongArmSprite, false);
            _clapRightLongVisual = CreateArm(_rightLongArmSprite, false);
            _clapLeftIncomingVisual = CreateArm(_leftClapSprite, true);
            _clapRightIncomingVisual = CreateArm(_rightClapSprite, true);
            RenderArms();
        }

        protected override void OnExecute() { }

        protected override void OnActiveTick(float deltaTime)
        {
            if (deltaTime <= 0f || Time.timeScale <= 0f)
                return;
            StopBody();
            double previous = _clapSeconds;
            _clapSeconds += deltaTime;
            if (!_clapTargetLocked && _clapSeconds >= _clapTimeline.TargetLockTime)
                LockTarget();
            if (_clapSeconds >= _clapTimeline.ClosingStartTime)
                _clapIndicator.Hide();
            if (!_clapImpactSent && _clapSeconds >= _clapTimeline.ImpactTime)
                EmitImpact();
            if (_clapTargetLocked && _clapTimeline.OverlapsDamageWindow(previous, _clapSeconds))
                DamageBand();
            if (!IsRunning)
                return;
            if (!Owner.HasTarget || Owner.IsDead)
            {
                Cancel();
                return;
            }
            RenderArms();
            if (IsRunning && _clapSeconds >= _clapTimeline.TotalDuration)
                Complete();
        }

        private void LockTarget()
        {
            _clapTargetLocked = true;
            float height = Mathf.Min(Mathf.Max(0.01f, _bandHeight), _clapArena.height);
            _clapLockedY = Mathf.Clamp(Owner.Target.position.y,
                _clapArena.yMin + height * 0.5f, _clapArena.yMax - height * 0.5f);
            _clapLockedX = Owner.Body.position.x;
            _clapBand = new Rect(_clapArena.xMin, _clapLockedY - height * 0.5f, _clapArena.width, height);
            _clapWarningEnd[0] = new Vector2(_clapArena.xMax, _clapLockedY);
            _clapIndicator.Show(new Vector2(_clapArena.xMin, _clapLockedY), _clapWarningEnd, height);
        }

        private BossClapArmVisual CreateArm(Sprite sprite, bool incoming)
        {
            return BossClapArmVisual.Create(Owner.transform, sprite, Mathf.Max(0.01f, _armWorldScale),
                incoming ? _clapSortingLayer : _longArmSortingLayer,
                incoming ? _clapSortingOrder : _longArmSortingOrder, _armMaterial, _outlinePixels,
                blocksPlayer: !incoming);
        }

        private void RenderArms()
        {
            if (_clapLeftLongVisual == null || _clapRightLongVisual == null)
                return;
            BossClapStage stage = CurrentStage;
            float progress = (float)_clapTimeline.GetStageProgress(_clapSeconds);
            float extension = stage == BossClapStage.Extend ? Eased(_extensionEasing, progress) :
                stage == BossClapStage.Retract ? 1f - Eased(_retractionEasing, progress) :
                stage == BossClapStage.Finished ? 0f : 1f;
            Vector2 leftHand = new Vector2(Mathf.LerpUnclamped(_clapLeftRestHand.x, _clapLeftLongOffscreen, extension),
                _clapLeftRestHand.y);
            Vector2 rightHand = new Vector2(Mathf.LerpUnclamped(_clapRightRestHand.x, _clapRightLongOffscreen, extension),
                _clapRightRestHand.y);
            _clapLeftLongVisual.PlaceHand(leftHand, false, -100000f, _clapLeftCut.x, _clapWorldZ);
            _clapRightLongVisual.PlaceHand(rightHand, true, _clapRightCut.x, 100000f, _clapWorldZ);
            _clapLeftLongVisual.SetVisible(true);
            _clapRightLongVisual.SetVisible(true);
            bool showIncoming = stage == BossClapStage.Close || stage == BossClapStage.Hold ||
                stage == BossClapStage.Retract;
            _clapLeftIncomingVisual.SetVisible(showIncoming);
            _clapRightIncomingVisual.SetVisible(showIncoming);
            if (!showIncoming)
                return;
            float closed = stage == BossClapStage.Close ? Eased(_closingEasing, progress) :
                stage == BossClapStage.Retract ? 1f - Eased(_retractionEasing, progress) : 1f;
            _clapLeftIncomingVisual.PlaceHand(new Vector2(
                Mathf.LerpUnclamped(_clapLeftOffscreen, _clapLockedX, closed), _clapLockedY),
                true, -100000f, 100000f, _clapWorldZ);
            _clapRightIncomingVisual.PlaceHand(new Vector2(
                Mathf.LerpUnclamped(_clapRightOffscreen, _clapLockedX, closed), _clapLockedY),
                false, -100000f, 100000f, _clapWorldZ);
        }

        private static float Eased(AnimationCurve curve, float progress) => progress <= 0f ? 0f :
            progress >= 1f ? 1f : curve != null ? Mathf.Clamp01(curve.Evaluate(progress)) : progress;

        private static Vector2 SpriteEdge(SpriteRenderer renderer, bool right)
        {
            Bounds bounds = renderer.sprite.bounds;
            float x = right ? bounds.max.x : bounds.min.x;
            if (renderer.flipX)
                x = -x;
            float y = renderer.flipY ? -bounds.center.y : bounds.center.y;
            return renderer.transform.TransformPoint(new Vector3(x, y, 0f));
        }

        private void GetOffscreenBounds()
        {
            float left = _clapArena.xMin;
            float right = _clapArena.xMax;
            Camera camera = _arenaCamera != null ? _arenaCamera : Camera.main;
            if (camera != null)
            {
                var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, _clapWorldZ));
                for (int i = 0; i < 4; i++)
                {
                    Ray ray = camera.ViewportPointToRay(new Vector3(i % 2, i / 2, 0f));
                    if (!plane.Raycast(ray, out float distance))
                        continue;
                    float x = ray.GetPoint(distance).x;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }
            }
            _clapLeftOffscreen = left - Mathf.Max(0f, _offscreenMargin);
            _clapRightOffscreen = right + Mathf.Max(0f, _offscreenMargin);
            // The outward fingertip crossing the boundary still leaves the palm visible inside it.
            // Move the whole short-hand region and its outline past that boundary instead.
            float scale = Mathf.Max(0.01f, _armWorldScale);
            float leftHandWidth = _leftShortArm.sprite.bounds.size.x * scale;
            float rightHandWidth = _rightShortArm.sprite.bounds.size.x * scale;
            float leftOutline = Mathf.Clamp(_outlinePixels, 0, 8) / _leftLongArmSprite.pixelsPerUnit * scale;
            float rightOutline = Mathf.Clamp(_outlinePixels, 0, 8) / _rightLongArmSprite.pixelsPerUnit * scale;
            _clapLeftLongOffscreen = _clapLeftOffscreen - leftHandWidth - leftOutline;
            _clapRightLongOffscreen = _clapRightOffscreen + rightHandWidth + rightOutline;
        }

        private void DamageBand()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = _hitTriggers;
            _clapOverlaps.Clear();
            Physics2D.OverlapBox(_clapBand.center, _clapBand.size, 0f, filter, _clapOverlaps);
            foreach (Collider2D collider in _clapOverlaps)
            {
                if (!IsRunning || Owner == null || Owner.IsDead)
                    break;
                if (collider == null || collider.transform.IsChildOf(Owner.transform))
                    continue;
                ModuleOwner targetOwner = collider.GetComponentInParent<ModuleOwner>();
                IDamagable target = collider.GetComponentInParent<IDamagable>();
                if (target == null && targetOwner != null)
                    target = targetOwner.GetComponentInChildren<IDamagable>();
                if (target == null && collider.attachedRigidbody != null)
                    target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
                if (target == null || target is Object obj && obj == null || target.IsDead ||
                    _clapSuccessfulHits.Contains(target))
                    continue;
                HealthModule health = target as HealthModule;
                if (health == null && targetOwner != null)
                    health = targetOwner.GetComponentInChildren<HealthModule>();
                if (health != null && health.IsInvulnerable)
                    continue;
                float previousHealth = health != null ? health.CurrentHealth : 0f;
                float sign = collider.bounds.center.y < _clapLockedY ? -1f : 1f;
                target.TakeDamage(_damage, Vector2.up * (sign * _knockback));
                if (_damage > 0f && (health == null || health.CurrentHealth < previousHealth))
                    _clapSuccessfulHits.Add(target);
            }
        }

        private void EmitImpact()
        {
            _clapImpactSent = true;
            Vector3 position = new Vector3(_clapLockedX, _clapLockedY, _clapWorldZ);
            if (_soundChannel != null && _clapSound != null)
                _soundChannel.RaiseEvent(new PlaySoundEvent().Init(position, _clapSound));
            if (_screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new CameraShakeRequestedEvent(this, _impactShake));
            if (_effectChannel != null && _impactEffect != null)
                _effectChannel.RaiseEvent(new EffectCreateEvent(_impactEffect,
                    new EffectPlayData(position, Quaternion.identity, Color.white)));
        }

        private void StopBody()
        {
            Owner.Movement?.Stop();
            if (Owner.Body != null)
                Owner.Body.linearVelocity = Vector2.zero;
        }

        protected override void OnStopped(bool cancelled)
        {
            _clapIndicator?.Hide();
            if (cancelled && _clapImpactSent && _screenFeedbackChannel != null)
                _screenFeedbackChannel.RaiseEvent(new CameraShakeStoppedEvent(this));
            RemoveArm(ref _clapLeftLongVisual);
            RemoveArm(ref _clapRightLongVisual);
            RemoveArm(ref _clapLeftIncomingVisual);
            RemoveArm(ref _clapRightIncomingVisual);
            if (_clapStateSaved)
            {
                if (_leftShortArm != null) _leftShortArm.enabled = _clapLeftWasEnabled;
                if (_rightShortArm != null) _rightShortArm.enabled = _clapRightWasEnabled;
                if (_clapFloatMotion != null) _clapFloatMotion.IsSuspended = _clapFloatWasSuspended;
                if (_clapBodyRenderer != null) _clapBodyRenderer.IsPhaseShakeSuspended = _clapPhaseShakeWasSuspended;
                _clapStateSaved = false;
            }
            if (Owner != null)
                StopBody();
        }

        private void RemoveArm(ref BossClapArmVisual visual)
        {
            if (visual == null)
                return;
            visual.SetVisible(false);
            Destroy(visual.gameObject);
            visual = null;
        }

        private void LateUpdate()
        {
            if (!IsRunning)
                return;
            if (_leftShortArm != null) _leftShortArm.enabled = false;
            if (_rightShortArm != null) _rightShortArm.enabled = false;
        }

        private void OnDrawGizmosSelected()
        {
            BossActor boss = GetComponentInParent<BossActor>();
            BossArenaModule arena = boss != null ? boss.GetComponentInChildren<BossArenaModule>() : null;
            if (arena != null)
            {
                Rect area = arena.Area;
                float height = Mathf.Min(Mathf.Max(0.01f, _bandHeight), area.height);
                float y = IsRunning && _clapTargetLocked ? _clapLockedY :
                    boss.HasTarget ? Mathf.Clamp(boss.Target.position.y,
                        area.yMin + height * 0.5f, area.yMax - height * 0.5f) : area.center.y;
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(new Vector3(area.center.x, y, boss.transform.position.z),
                    new Vector3(area.width, height, 0f));
            }
            Gizmos.color = Color.cyan;
            if (_leftShortArm != null && _leftShortArm.sprite != null)
                Gizmos.DrawWireSphere(SpriteEdge(_leftShortArm, true), 0.12f);
            if (_rightShortArm != null && _rightShortArm.sprite != null)
                Gizmos.DrawWireSphere(SpriteEdge(_rightShortArm, false), 0.12f);
        }
    }
}
