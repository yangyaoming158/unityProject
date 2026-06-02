using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class EnemySkeleton : Enemy,ICounterable
    {
        public bool CanBeCounter { get => canBeStunned; }

        protected override void BuildStates()
        {
            idleState = new Enemy_IdleState(this, stateMachine, AnimParam.Idle);
            moveState = new Enemy_MoveState(this, stateMachine, AnimParam.Move);
            attackState = new Enemy_AttackState(this, stateMachine, AnimParam.Attack);
            battleState = new Enemy_BattleState(this, stateMachine, AnimParam.Battle);
            deadState = new Enemy_DeadState(this, stateMachine, AnimParam.Dead);
            stunnedState = new Enemy_StunnedState(this, stateMachine, AnimParam.Stunned);
        }

        protected override void Start()
        {
            base.Start();
            stateMachine.Initialize(idleState);
        }

        public void HandleCounter()
        {
            if(CanBeCounter is false)
                return;
            stateMachine.ChangeState(stunnedState);
        }

    }
}
