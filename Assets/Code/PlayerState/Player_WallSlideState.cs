using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_WallSlideState : PlayerState
    {
        public Player_WallSlideState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            if (Core.JumpPressed)
            {
                stateMachine.ChangeState(player.wallJumpState);
                return;
            }
            if (Core.IsGrounded)
            {
                stateMachine.ChangeState(player.idleState);

            }
            if(!Core.IsWallSliding)
            {
                stateMachine.ChangeState(player.jumpState);
            }

        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();
            Core.HandleSlideSpeed();
            Core.HandleDirection();
            Core.ApplyMovement();
        }
    }
}
