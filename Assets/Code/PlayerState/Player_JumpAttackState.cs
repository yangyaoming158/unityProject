using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_JumpAttackState : PlayerState
    {
        private bool touchedGround;
        public Player_JumpAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }
        public override void Enter()
        {
            base.Enter();
            stateTimer = 4f; // safety net for jump-attack landing/trigger
            touchedGround = false;
            Core.SetRigidbodyVelocity(player.jumpAttackVelocity.x*Core.FacingDirection, player.jumpAttackVelocity.y);
        }
        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (Core.IsGrounded && touchedGround == false)
            {
                touchedGround = true;
                animator.SetTrigger(AnimParam.JumpAttackTrigger);
                Core.SetRigidbodyVelocity(0, 0);
            }
            else if (touchedGround && !Core.IsGrounded && !triggerCalled)
            {
                touchedGround = false; // slid off the edge before recovery; resume falling
            }

            if (stateTimer < 0)
                stateMachine.ChangeState(player.idleState);

            if (triggerCalled)
            {
                stateMachine.ChangeState(player.idleState);
            }
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();
            if (!touchedGround)
            {
                // 在空中时，应用重力
                Core.HandleGravity();

                // 可选：如果你想允许空中稍微调整位置，可以加 HandleDirection
                // Core.HandleDirection(); 

                Core.ApplyMovement();
            }
            else
            {
                // 落地后，设置为0，或者应用摩擦力
                Core.SetRigidbodyVelocity(0, 0);
            }
        }

    }
}
