using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_IdleState : Enemy_GroundedState
    {
        public Enemy_IdleState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            enemy.Core.SetVelocity(0, 0);
            stateTimer = enemy.idleTime;
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (stateTimer < 0)
            {
                stateMachine.ChangeState(enemy.moveState);
            }
        }
    }
}
