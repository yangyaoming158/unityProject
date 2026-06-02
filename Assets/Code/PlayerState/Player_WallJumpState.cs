using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_WallJumpState : PlayerState
    {
        public Player_WallJumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            Core.PerformWallJump();
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            if (!Core.IsWallSliding)
            {
                stateMachine.ChangeState(player.jumpState);
            }

            if (Core.IsWallSliding&&Core.Rb.linearVelocity.y < 0)
            {
                stateMachine.ChangeState(player.wallSlideState);
            }
        }
        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            Core.HandleGravity();
            Core.HandleDirection();
            Core.ApplyMovement();
        }

    }
}
