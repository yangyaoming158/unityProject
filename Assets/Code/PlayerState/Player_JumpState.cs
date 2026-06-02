using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_JumpState : PlayerState
    {
        public Player_JumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }
        public override void HandleInput()
        {
            base.HandleInput();

            if (Core.IsGrounded&&Mathf.Abs(Core.Rb.linearVelocity.y) < 0.1f)
            {
                stateMachine.ChangeState(player.idleState);
            }

            if (Core.IsWallSliding && Core.Rb.linearVelocity.y < 0 && !Core.IsGrounded&&!Core.IsWallJumpLocked)
            {
                stateMachine.ChangeState(player.wallSlideState);
            }

            if (Core.AttackPressed)
            {
                stateMachine.ChangeState(player.jumpAttackState);
            }

        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            Core.CheckFlip();
            Core.HandleDirection();
            // 关键：在空中时，我们仍然需要调用 HandleJump()！
            // 因为 HandleJump() 不仅仅是“开始跳跃”，它还负责检测“提前松手”以实现小跳。
            Core.HandleJump();
            Core.HandleGravity();
            Core.ApplyMovement();
        }

    }
}
