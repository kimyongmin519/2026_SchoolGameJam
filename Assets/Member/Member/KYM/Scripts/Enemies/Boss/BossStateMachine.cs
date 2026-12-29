using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    /// <summary>States are allocated once. State callbacks can safely cancel the current action.</summary>
    public sealed class BossStateMachine
    {
        private readonly Boss _owner;
        private readonly State[] _states;
        private State _current;
        private float _resumeMovementAfterStun;

        public BossStateType CurrentState => _current?.Type ?? BossStateType.Idle;

        public BossStateMachine(Boss owner)
        {
            _owner = owner;
            _states = new State[]
            {
                new IdleState(this), new MoveState(this), new SkillState(this),
                new RecoveryState(this), new DeathState(this), new StunState(this), new PhaseTransitionState(this)
            };
        }

        public void Start(BossStateType state)
        {
            Stop();
            Change(state);
        }

        public void Change(BossStateType state)
        {
            if (_current?.Type == state || _current?.Type == BossStateType.Death)
                return;
            _current?.Exit();
            _current = _states[(int)state];
            State entered = _current;
            entered.Enter();
            if (_current == entered && _owner.isActiveAndEnabled)
                _owner.NotifyStateChanged(state);
        }

        public void Tick(float deltaTime) => _current?.Tick(deltaTime);

        public void Stop()
        {
            State previous = _current;
            _current = null;
            previous?.Exit();
        }

        private void Decide()
        {
            if (!_owner.HasTarget)
                Change(BossStateType.Idle);
            else if (_resumeMovementAfterStun > 0f)
                Change(BossStateType.Move);
            else if (_owner.Skills.HasReadySkill())
                Change(BossStateType.Skill);
            else
                Change(BossStateType.Move);
        }

        private abstract class State
        {
            protected readonly BossStateMachine Machine;
            protected Boss Owner => Machine._owner;
            public abstract BossStateType Type { get; }
            protected State(BossStateMachine machine) => Machine = machine;
            public virtual void Enter() { }
            public virtual void Exit() { }
            public abstract void Tick(float deltaTime);
        }

        private sealed class IdleState : State
        {
            public override BossStateType Type => BossStateType.Idle;
            public IdleState(BossStateMachine machine) : base(machine) { }
            public override void Enter() => Owner.Movement.Stop();
            public override void Tick(float deltaTime) => Machine.Decide();
        }

        private sealed class MoveState : State
        {
            private float _resumeRemaining;
            public override BossStateType Type => BossStateType.Move;
            public MoveState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                _resumeRemaining = Machine._resumeMovementAfterStun;
                Machine._resumeMovementAfterStun = 0f;
            }
            public override void Exit() => Owner.Movement.Stop();
            public override void Tick(float deltaTime)
            {
                if (_resumeRemaining > 0f)
                {
                    _resumeRemaining = Mathf.Max(0f, _resumeRemaining - deltaTime);
                    Owner.Movement.Move(deltaTime);
                    return;
                }
                Machine.Decide();
                if (Machine._current == this)
                    Owner.Movement.Move(deltaTime);
            }
        }

        private sealed class SkillState : State
        {
            public override BossStateType Type => BossStateType.Skill;
            public SkillState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                Owner.Movement.Stop();
                if (!Owner.Skills.TryStartNext())
                    Machine.Change(BossStateType.Idle);
            }
            public override void Exit()
            {
                Owner.Skills.CancelCurrent();
                Owner.Movement.Stop();
            }
            public override void Tick(float deltaTime)
            {
                Owner.Skills.TickCurrent(deltaTime);
                if (Machine._current == this && !Owner.Skills.IsRunning)
                    Machine.Change(Owner.HasTarget ? BossStateType.Recovery : BossStateType.Idle);
            }
        }

        private sealed class RecoveryState : State
        {
            private float _remaining;
            public override BossStateType Type => BossStateType.Recovery;
            public RecoveryState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                Owner.Movement.Stop();
                _remaining = Owner.Skills.Recovery;
            }
            public override void Tick(float deltaTime)
            {
                _remaining -= deltaTime;
                if (!Owner.HasTarget || _remaining <= 0f)
                    Machine.Decide();
            }
        }

        private sealed class PhaseTransitionState : State
        {
            public override BossStateType Type => BossStateType.PhaseTransition;
            public PhaseTransitionState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                Owner.Skills.CancelCurrent();
                Owner.Movement.Stop();
            }
            public override void Tick(float deltaTime)
            {
                Owner.Movement.Stop();
                if (Owner.Phases == null || !Owner.Phases.IsTransitioning)
                    Machine.Decide();
            }
        }

        private sealed class StunState : State
        {
            public override BossStateType Type => BossStateType.Stun;
            public StunState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                Owner.Skills.CancelCurrent();
                Owner.Movement.Stop();
                Owner.GetComponentInChildren<KYM.Enemies.Bosses.BossRenderer>()?.PlayStun();
            }
            public override void Exit()
            {
                Owner.GetComponentInChildren<KYM.Enemies.Bosses.BossRenderer>()?.StopStun();
            }
            public override void Tick(float deltaTime)
            {
                Owner.Movement.Stop();
                Owner.TickStun(deltaTime);
                if (Owner.StunRemaining <= 0f)
                {
                    Machine._resumeMovementAfterStun = 0.5f;
                    Machine.Decide();
                }
            }
        }

        private sealed class DeathState : State
        {
            public override BossStateType Type => BossStateType.Death;
            public DeathState(BossStateMachine machine) : base(machine) { }
            public override void Enter()
            {
                Owner.Skills.CancelCurrent();
                Owner.Movement.Stop();
            }
            public override void Tick(float deltaTime) { }
        }
    }
}
