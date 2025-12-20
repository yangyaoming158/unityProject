using UnityEngine;

public abstract class PlayerState:EntityState
{
    protected Player player;


    // --- 新增：持有对 PlayerController 的便捷引用 ---
    protected PlayerController core;
    

    public PlayerState(Player player, StateMachine stateMachine, string stateName):base(stateMachine,stateName)
    {
        this.player = player;

        this.core = player.CoreController; // 在构造时直接获取引用
        this.animator = player.animator;
    }

    public override void Enter()
    {
        base.Enter();
        
    }

    // 我们将 Update 分成处理输入和处理逻辑两部分，更清晰
    public override void HandleInput() {
        base.HandleInput();

        if (Input.GetKeyDown(KeyCode.LeftShift)&&core.CanDash)
        {
            stateMachine.ChangeState(player.dashState);
        }
    }

    

    public override void LogicUpdate() {
        base .LogicUpdate();
    }

    // --- 新增：用于处理物理逻辑的方法 ---
    public override void PhysicsUpdate() { 
        base.PhysicsUpdate();
    }

    public override void Exit()
    {
        base.Exit();
        

    }
}