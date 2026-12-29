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
        [Header("휘두르기")]
        [Tooltip("선택 사항. 나중에 비주얼 프리팹을 연결할 수 있습니다. 기본은 사각형입니다.")]
        [SerializeField] private GameObject _swingVisualPrefab;
        [SerializeField, Min(0.05f)] private float _swingDuration = 0.6f;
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
        private Sprite _placeholderSprite;
        private float _swingElapsed;
        private bool _hit;
        private bool _right;

        protected override float PatternDuration => Mathf.Max(0.05f, _swingDuration);
        protected override string PreparationState => _right ? _rightPreparationState : _leftPreparationState;
        protected override bool HasPreparationStates =>
            !string.IsNullOrWhiteSpace(_leftPreparationState) && !string.IsNullOrWhiteSpace(_rightPreparationState);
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
            Vector3 position = new Vector3(_half.center.x, _half.center.y, Owner.transform.position.z);
            _swing = _swingVisualPrefab != null
                ? Instantiate(_swingVisualPrefab, position, Quaternion.identity)
                : new GameObject("Half Arena Swing");
            _swing.transform.position = position;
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
            UpdateSwing(0f);
        }

        protected override void OnPatternTick(float deltaTime)
        {
            _swingElapsed += deltaTime;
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

        private void UpdateSwing(float progress)
        {
            if (_swing != null)
                _swing.transform.rotation = Quaternion.Euler(0f, 0f,
                    Mathf.Lerp(_startAngle, _endAngle, Mathf.SmoothStep(0f, 1f, progress)) * (_right ? -1f : 1f));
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
                Destroy(_swing);
            }
            if (_placeholderSprite != null)
                Destroy(_placeholderSprite);
        }
    }
}
