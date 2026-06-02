using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_MoveState : Enemy_GroundedState
    {
        public Enemy_MoveState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            if (enemy.Core.IsLedgeDetected || enemy.Core.IsTouchingWall)
                enemy.Core.Flip();
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            enemy.Core.SetVelocityX(enemy.moveSpeed*enemy.Core.FacingDirection);
            if (enemy.Core.IsLedgeDetected||enemy.Core.IsTouchingWall)
            {
                enemy.Core.SetVelocityX(0);
                stateMachine.ChangeState(enemy.idleState);

            }
        }

    }
}
