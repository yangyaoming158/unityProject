using UnityEngine;

public class Player_JumpState : PlayerState
{
    public Player_JumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }
    public override void Enter()
    {
        base.Enter();
    }
    public override void HandleInput()
    {
        base.HandleInput();

        
        if (core.IsGrounded&&Mathf.Abs(core._rb.linearVelocity.y) < 0.1f)
        {
            stateMachine.ChangeState(player.idleState);
        }

        if (core.IsWallSliding && core._rb.linearVelocity.y < 0 && !core.IsGrounded&&!core.IsWallJumpLocked)
        {
            stateMachine.ChangeState(player.wallSlideState);
        }

        if (Input.GetMouseButtonDown(0))
        {
            stateMachine.ChangeState(player.jumpAttackState);
        }

    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();


        core.CheckFlip();
        core.HandleDirection();
        // 关键：在空中时，我们仍然需要调用 HandleJump()！
        // 因为 HandleJump() 不仅仅是“开始跳跃”，它还负责检测“提前松手”以实现小跳。
        core.HandleJump();
        core.HandleGravity();
        core.ApplyMovement();
    }

    public override void Exit()
    {
        base.Exit();
        
    }
}
