using UnityEngine;

public class Player_MoveState : PlayerState
{
    public Player_MoveState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) { }

    public override void Enter()
    {
        base.Enter();
    }
    public override void HandleInput()
    {
        base.HandleInput();

        // 当没有水平移动输入时，切换回待机状态
        if (core.FrameInput.x == 0)
        {
            stateMachine.ChangeState(player.idleState);
        }

        

        // 如果正在向上 → JumpState
        if (!core.IsGrounded && core._rb.linearVelocity.y > 0 )
        {
            stateMachine.ChangeState(player.jumpState);
        }

        if (Input.GetMouseButtonDown(0))
        {
            stateMachine.ChangeState(player.basicAttackState);
        }
        if (Input.GetMouseButtonDown(1))
            stateMachine.ChangeState(player.counterAttackState);
    }



    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        core.CheckFlip();
        core.HandleDirection();
        core.HandleJump();
        core.HandleGravity();
        core.ApplyMovement();
    }

    public override void Exit()
    {
        base.Exit();
    }
}