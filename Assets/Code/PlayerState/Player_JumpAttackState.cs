using UnityEngine;

public class Player_JumpAttackState : PlayerState
{
    private bool touchedGround;
    public Player_JumpAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }
    public override void Enter()
    {
        base.Enter();
        touchedGround = false;
        core.SetRigidbodyVelocity(player.jumpAttackVelocity.x*core.FacingDirection, player.jumpAttackVelocity.y);
    }
    public override void LogicUpdate()
    {
        base.LogicUpdate();
        if (core.IsGrounded && touchedGround == false)
        {
            touchedGround = true;
            animator.SetTrigger("JumpAttackTrigger");
            core.SetRigidbodyVelocity(0, 0);
        }

        if(triggerCalled&& core.IsGrounded)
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
            core.HandleGravity();

            // 可选：如果你想允许空中稍微调整位置，可以加 HandleDirection
            // core.HandleDirection(); 

            core.ApplyMovement();
        }
        else
        {
            // 落地后，设置为0，或者应用摩擦力
            core.SetRigidbodyVelocity(0, 0);
        }
    }

    public override void Exit()
    {
        base.Exit();
    }
}
