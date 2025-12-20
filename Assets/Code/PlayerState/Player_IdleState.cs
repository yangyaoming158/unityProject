using Unity.VisualScripting;
using UnityEngine;

public class Player_IdleState : PlayerState
{
    public Player_IdleState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) { }


    public override void Enter()
    {
        base.Enter();
    }

    public override void HandleInput()
    {
        base.HandleInput();

        // 当有水平移动输入时，切换到移动状态
        if (core.FrameInput.x != 0)
        {
            stateMachine.ChangeState(player.moveState);
        }

       
        // 如果正在向上 → JumpState
        if (!core.IsGrounded && core._rb.linearVelocity.y != 0)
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
        // 在 Idle 状态下，持续应用地面减速和重力
        core.HandleDirection(); // 调用这个方法来处理减速
        core.HandleJump();
        core.HandleGravity();
        core.ApplyMovement(); // 应用最终速度
    }

    public override void Exit()
    {
        base.Exit();
    }

}