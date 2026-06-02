using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_IdleState : PlayerState
    {
        public Player_IdleState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) { }

        public override void HandleInput()
        {
            base.HandleInput();

            // 当有水平移动输入时，切换到移动状态
            if (Core.FrameInput.x != 0)
            {
                stateMachine.ChangeState(player.moveState);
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
            // 在 Idle 状态下，持续应用地面减速和重力
            Core.HandleDirection(); // 调用这个方法来处理减速
            Core.HandleJump();
            Core.HandleGravity();
            Core.ApplyMovement(); // 应用最终速度
        }

    }
}
