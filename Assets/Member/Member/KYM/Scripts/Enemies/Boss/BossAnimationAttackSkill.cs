using Member.Member.KYM.Scripts.Agents;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public abstract class BossAnimationAttackSkill : BossSkill
    {
        [Header("준비 애니메이션 / 공격 이벤트")]
        [Tooltip("Animator 상태 이름. 클립의 AttackEventTrigger에서 공격을 시작합니다.")]
        [SerializeField] private string _preparationState;

        private BossRenderer _renderer;
        private AgentTrigger _trigger;
        private bool _attackRequested;
        private bool _animationFinished;
        private float _attackElapsed;

        protected override float WindupDuration => 0f;
        protected override float ActiveDuration => float.PositiveInfinity;
        protected override bool IsExecutionReady => _attackRequested;
        protected override bool IsTargetInRange(Boss boss) => true;
        protected abstract float PatternDuration { get; }
        protected virtual string PreparationState => _preparationState;
        protected virtual bool HasPreparationStates => !string.IsNullOrWhiteSpace(_preparationState);

        protected override bool CanExecute(Boss boss) =>
            HasPreparationStates &&
            boss.GetModule<BossRenderer>() != null &&
            boss.GetModule<BossRenderer>().GetComponent<AgentTrigger>() != null;

        protected sealed override void OnStarted()
        {
            _attackRequested = false;
            _animationFinished = false;
            _attackElapsed = 0f;
            _renderer = Owner.GetModule<BossRenderer>();
            _trigger = _renderer.GetComponent<AgentTrigger>();
            _trigger.OnAttackEvent += RequestAttack;
            _trigger.OnAnimationEndEvent += FinishAnimation;
            _renderer.AnimationFinished += FinishAnimation;
            OnPreparing();
            _renderer.Play(PreparationState, true);
            if (!_renderer.IsPlayingAnimation)
            {
                Debug.LogWarning($"{name}: 준비 애니메이션을 재생할 수 없어 스킬을 취소합니다.", this);
                Cancel();
            }
        }

        private void RequestAttack()
        {
            if (IsRunning && Time.timeScale > 0f)
                _attackRequested = true;
        }

        private void FinishAnimation()
        {
            _animationFinished = true;
            if (IsRunning && !_attackRequested)
            {
                Debug.LogWarning($"{name}: 준비 클립에 AttackEventTrigger가 없어 스킬을 취소합니다.", this);
                Cancel();
            }
        }

        protected sealed override void OnActiveTick(float deltaTime)
        {
            _attackElapsed += deltaTime;
            OnPatternTick(deltaTime);
            if (_animationFinished && _attackElapsed >= PatternDuration)
                Complete();
        }

        protected sealed override void OnStopped(bool cancelled)
        {
            if (_trigger != null)
            {
                _trigger.OnAttackEvent -= RequestAttack;
                _trigger.OnAnimationEndEvent -= FinishAnimation;
            }
            if (_renderer != null)
                _renderer.AnimationFinished -= FinishAnimation;
            OnPatternStopped(cancelled);
            _renderer?.Stop();
        }

        protected virtual void OnPreparing() { }
        protected virtual void OnPatternTick(float deltaTime) { }
        protected virtual void OnPatternStopped(bool cancelled) { }
    }
}
