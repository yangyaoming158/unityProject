using UnityEngine;

public class Player_WallJumpState : PlayerState
{
    public Player_WallJumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        core.PerformWallJump();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        
        if (!core.IsWallSliding)
        {
            stateMachine.ChangeState(player.jumpState);
        }

        if (core.IsWallSliding&&core._rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.wallSlideState);
        }
    }
    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        core.HandleGravity();
        core.HandleDirection();
        core.ApplyMovement();
    }

}
