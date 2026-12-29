using System.Collections.Generic;
using GDH;
using GGMLib.ModuleSystems;
using KYM.CombatSystem;
using KYM.Enemies.Bosses;
using UnityEngine;

namespace Member.Member.KYM.Scripts.Enemies.Boss
{
    public class BossHalfArenaSweepSkill : BossAnimationAttackSkill
    {
        [Header("방향별 준비 애니메이션")]
        [Tooltip("왼쪽 반쪽을 공격할 때 재생할 Animator 상태 이름입니다.")]
        [SerializeField] private string _leftPreparationState;
        [Tooltip("오른쪽 반쪽을 공격할 때 재생할 Animator 상태 이름입니다.")]
        [SerializeField] private string _rightPreparationState;
        [Header("2페이즈 방향별 준비 애니메이션")]
        [Tooltip("비워 두면 왼쪽 기본 준비 상태를 사용합니다.")]
        [SerializeField] private string _phaseTwoLeftPreparationState;
        [Tooltip("비워 두면 오른쪽 기본 준비 상태를 사용합니다.")]
        [SerializeField] private string _phaseTwoRightPreparationState;
        [Header("휘두르기")]
        [Tooltip("선택 사항. 나중에 비주얼 프리팹을 연결할 수 있습니다. 기본은 사각형입니다.")]
        [SerializeField] private GameObject _swingVisualPrefab;
        [Tooltip("너드의 부착 지점입니다. 미지정 시 보스 루트를 사용합니다.")]
        [SerializeField] private Transform _swingAnchor;
        [SerializeField] private Vector3 _swingAnchorOffset;
        [Tooltip("스프라이트 영역 안의 회전축입니다. (0, 0.5)는 전완의 왼쪽 끝 중앙입니다.")]
        [SerializeField] private Vector2 _visualPivot = new Vector2(0f, 0.5f);
        [SerializeField] private bool _fitVisualToArea = true;
        [SerializeField, Min(0f)] private float _reachPadding = 0.5f;
        [SerializeField, Min(0.05f)] private float _swingDuration = 0.6f;
        [Tooltip("Finger가 투명한 상태에서 원래 색상으로 나타나는 시간입니다. 0이면 즉시 표시합니다.")]
        [SerializeField, Min(0f)] private float _fadeInDuration = 0.1f;
        [SerializeField] private AnimationCurve _swingEasing = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private float _startAngle = -80f;
        [SerializeField] private float _endAngle = 80f;
        [SerializeField, Range(0f, 1f)] private float _hitProgress = 0.5f;
        [SerializeField] private Color _placeholderColor = new Color(1f, 0.5f, 0.2f, 0.8f);
        [Header("선택한 반쪽 영역 피해")]
        [SerializeField, Min(0f)] private float _damage = 15f;
        [SerializeField, Min(0f)] private float _knockback = 3f;
        [SerializeField] private LayerMask _damageLayers;
        [SerializeField] private bool _hitTriggers = true;

        private readonly List<Collider2D> _results = new List<Collider2D>();
        private readonly HashSet<IDamagable> _hitTargets = new HashSet<IDamagable>();
        private readonly Vector2[] _rangeTarget = new Vector2[1];
        private AttackRangeIndicatorModule _indicator;
        private Rect _half;
        private GameObject _swing;
        private GameObject _swingPivot;
        private SpriteRenderer _swingRenderer;
        private Color _swingColor;
        private float _swingProgress;
        private Sprite _placeholderSprite;
        private float _swingElapsed;
        private bool _hit;
        private bool _right;

        protected override float PatternDuration => Mathf.Max(0.05f, _swingDuration);
        protected override string PreparationState => GetPreparationState(_right);
        protected override bool HasPreparationStates =>
            !string.IsNullOrWhiteSpace(GetPreparationState(false)) &&
            !string.IsNullOrWhiteSpace(GetPreparationState(true));

        private string GetPreparationState(bool right)
        {
            if (Owner != null && Owner.Phases != null && Owner.Phases.CurrentPhase >= 2)
            {
                string phaseTwoState = right ? _phaseTwoRightPreparationState : _phaseTwoLeftPreparationState;
                if (!string.IsNullOrWhiteSpace(phaseTwoState))
                    return phaseTwoState;
            }
            return right ? _rightPreparationState : _leftPreparationState;
        }

        protected override bool CanExecute(Boss boss) => base.CanExecute(boss) &&
            boss.GetModule<BossArenaModule>() != null && boss.GetModule<AttackRangeIndicatorModule>() != null;

        protected override void OnPreparing()
        {
            _right = Random.value >= 0.5f;
            _half = Owner.GetModule<BossArenaModule>().GetHalf(_right);
            _swingElapsed = 0f;
            _hit = false;
            _hitTargets.Clear();
            _indicator = Owner.GetModule<AttackRangeIndicatorModule>();
            _rangeTarget[0] = new Vector2(_half.center.x, _half.yMax);
            _indicator.Show(new Vector2(_half.center.x, _half.yMin), _rangeTarget, _half.width);
        }

        protected override void OnExecute()
        {
            _indicator.Hide();
            _swingPivot = new GameObject("Attached Forearm Pivot");
            _swingPivot.transform.SetParent(Owner.transform, true);
            UpdateSwing(0f);
            _swing = _swingVisualPrefab != null
                ? Instantiate(_swingVisualPrefab, _swingPivot.transform, false)
                : new GameObject("Half Arena Swing");
            _swing.transform.SetParent(_swingPivot.transform, false);
            _swing.transform.localPosition = Vector3.zero;
            _swing.transform.localRotation = Quaternion.identity;
            _swing.SetActive(true);
            if (_swingVisualPrefab == null)
            {
                var visual = _swing.AddComponent<SpriteRenderer>();
                _placeholderSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f), 1f);
                visual.sprite = _placeholderSprite;
                visual.color = _placeholderColor;
                visual.sortingOrder = 6;
                _swing.transform.localScale = new Vector3(_half.width, _half.height * 0.25f, 1f);
            }
            _swingRenderer = _swing.GetComponentInChildren<SpriteRenderer>();
            if (_swingRenderer != null)
            {
                _swingColor = _swingRenderer.color;
                UpdateSwingOpacity();
            }
            AlignForearmPivot();
            UpdateSwing(0f);
        }

        private void AlignForearmPivot()
        {
            SpriteRenderer visual = _swing.GetComponentInChildren<SpriteRenderer>();
            if (visual == null || visual.sprite == null)
                return;
            Bounds bounds = visual.sprite.bounds;
            Vector3 localPivot = new Vector3(
                Mathf.LerpUnclamped(bounds.min.x, bounds.max.x, _visualPivot.x),
                Mathf.LerpUnclamped(bounds.min.y, bounds.max.y, _visualPivot.y), 0f);
            if (_fitVisualToArea)
            {
                Vector2 anchor = _swingPivot.transform.position;
                float reach = 0f;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 corner = new Vector2(i % 2 == 0 ? _half.xMin : _half.xMax,
                        i / 2 == 0 ? _half.yMin : _half.yMax);
                    reach = Mathf.Max(reach, Vector2.Distance(anchor, corner));
                }
                Vector3 tip = new Vector3(bounds.max.x, localPivot.y, 0f);
                float currentReach = Vector3.Distance(visual.transform.TransformPoint(localPivot),
                    visual.transform.TransformPoint(tip));
                if (currentReach > 0.0001f)
                    _swing.transform.localScale *= Mathf.Max(1f, (reach + _reachPadding) / currentReach);
            }
            // Move the cut end onto the attachment, independent of the sprite's imported pivot.
            _swing.transform.position += _swingPivot.transform.position - visual.transform.TransformPoint(localPivot);
        }

        protected override void OnPatternTick(float deltaTime)
        {
            _swingElapsed += deltaTime;
            UpdateSwingOpacity();
            float progress = Mathf.Clamp01(_swingElapsed / PatternDuration);
            UpdateSwing(progress);
            if (!_hit && progress >= _hitProgress)
            {
                _hit = true;
                ApplyHalfDamage();
            }
            if (progress >= 1f && _swing != null)
                _swing.SetActive(false);
        }

        private void UpdateSwingOpacity()
        {
            if (_swingRenderer == null)
                return;
            float opacity = _fadeInDuration > 0f ? Mathf.Clamp01(_swingElapsed / _fadeInDuration) : 1f;
            Color color = _swingColor;
            color.a *= Mathf.SmoothStep(0f, 1f, opacity);
            _swingRenderer.color = color;
        }

        private void UpdateSwing(float progress)
        {
            _swingProgress = progress;
            if (_swingPivot == null || Owner == null)
                return;
            Transform anchor = _swingAnchor != null ? _swingAnchor : Owner.transform;
            _swingPivot.transform.position = anchor.TransformPoint(_swingAnchorOffset);
            Vector3 parentScale = Owner.transform.lossyScale;
            _swingPivot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                (_right ? 1f : -1f) / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
            float eased = progress <= 0f ? 0f : progress >= 1f ? 1f :
                _swingEasing != null ? _swingEasing.Evaluate(progress) : progress;
            float angle = Mathf.LerpUnclamped(_startAngle, _endAngle, eased);
            // Both directions sweep the same way while remaining on their chosen half.
            _swingPivot.transform.rotation = Quaternion.Euler(0f, 0f, _right ? -angle : 180f + angle);
        }

        private void LateUpdate()
        {
            if (IsRunning && _swingPivot != null)
                UpdateSwing(_swingProgress);
        }

        private void ApplyHalfDamage()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(_damageLayers);
            filter.useTriggers = _hitTriggers;
            _results.Clear();
            Physics2D.OverlapBox(_half.center, _half.size, 0f, filter, _results);
            foreach (Collider2D collider in _results)
            {
                if (!IsRunning || !Owner.isActiveAndEnabled || Owner.IsDead)
                    break;
                if (collider == null || collider.transform.IsChildOf(Owner.transform))
                    continue;
                IDamagable target = collider.GetComponentInParent<IDamagable>();
                if (target == null)
                {
                    ModuleOwner owner = collider.GetComponentInParent<ModuleOwner>();
                    if (owner != null)
                        target = owner.GetComponentInChildren<IDamagable>();
                    else if (collider.attachedRigidbody != null)
                        target = collider.attachedRigidbody.GetComponentInChildren<IDamagable>();
                }
                if (target == null || target is Object obj && obj == null || target.IsDead ||
                    target is Component component && (!component.gameObject.activeInHierarchy ||
                        component.transform.IsChildOf(Owner.transform)) || !_hitTargets.Add(target))
                    continue;
                Vector2 direction = (Vector2)collider.bounds.center - _half.center;
                target.TakeDamage(_damage, (direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up) * _knockback);
            }
        }

        protected override void OnPatternStopped(bool cancelled)
        {
            _indicator?.Hide();
            if (_swing != null)
            {
                _swing.SetActive(false);
            }
            if (_swingPivot != null)
                Destroy(_swingPivot);
            _swing = null;
            _swingPivot = null;
            _swingRenderer = null;
            if (_placeholderSprite != null)
                Destroy(_placeholderSprite);
        }
    }
}
