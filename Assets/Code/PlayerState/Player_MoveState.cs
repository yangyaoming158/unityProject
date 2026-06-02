using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_MoveState : PlayerState
    {
        public Player_MoveState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) { }

        public override void HandleInput()
        {
            base.HandleInput();

            // 当没有水平移动输入时，切换回待机状态
            if (Core.FrameInput.x == 0)
            {
                stateMachine.ChangeState(player.idleState);
            }

            // 如果正在向上 → JumpState
            if (!Core.IsGrounded)
            {
                stateMachine.ChangeState(player.jumpState);
            }

            if (Core.AttackPressed)
            {
                stateMachine.ChangeState(player.basicAttackState);
            }
            if (Core.CounterPressed)
                stateMachine.ChangeState(player.counterAttackState);
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            Core.CheckFlip();
            Core.HandleDirection();
            Core.HandleJump();
            Core.HandleGravity();
            Core.ApplyMovement();
        }

    }
}
