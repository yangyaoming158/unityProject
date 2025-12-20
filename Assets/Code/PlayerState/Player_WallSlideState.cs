using UnityEngine;

public class Player_WallSlideState : PlayerState
{
    public Player_WallSlideState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }

    

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (core._frameInput.JumpDown)
        {
            stateMachine.ChangeState(player.wallJumpState);
            return;
        }
        if (core.IsGrounded)
        {
            stateMachine.ChangeState(player.idleState);
            
        }
        if(!core.IsWallSliding)
        {
            stateMachine.ChangeState(player.jumpState);
        }

        

    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
        core.HandleSlideSpeed();
        core.HandleDirection();
        core.ApplyMovement();
    }
}
