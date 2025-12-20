using UnityEngine;

public class Player_DashState : PlayerState
{
    private float _dashTimer;
    public Player_DashState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }
    public override void Enter()
    {
        base.Enter();
        // 1. 开启冲刺标记
        core.StartDashEffect();
        // 2. 初始化计时器
        _dashTimer = core._stats.DashDuration; // 假设你在 Stats 里加了这个变量
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        _dashTimer -= Time.deltaTime;

        // --- 退出条件 ---
        if (_dashTimer <= 0)
        {
            if (core.IsGrounded)
                stateMachine.ChangeState(player.idleState);
            else
                stateMachine.ChangeState(player.jumpState);
        }

        // 可选：允许在冲刺结束前跳跃取消冲刺（Dash Jump）
        if (core._frameInput.JumpDown)
        {
            stateMachine.ChangeState(player.jumpState);
        }

        if (core.IsWallSliding)
        {
            if (core.IsGrounded)
                stateMachine.ChangeState(player.idleState);
            else stateMachine.ChangeState(player.wallSlideState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        // 1. 关闭冲刺标记并开始冷却
        core.StopDashEffect();
        // 3. 关键：重置刚体速度，防止冲刺的巨大惯性带入下一个状态
        // 这样玩家在冲刺结束后会有一个自然的停顿或回落，而不是飞出去
        core.SetRigidbodyVelocity(0, 0);
        //animator.SetBool("Grounded", true);
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();

        // --- 核心物理 ---
        // 在 Dash 状态下，我们 *不* 调用 HandleGravity 或 HandleDirection。
        // 我们只调用 PerformDash，强制角色以固定速度直线飞行。
        core.PerformDash();
    }
}
    

