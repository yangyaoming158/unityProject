using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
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
            Core.StartDashEffect();
            // 2. 初始化计时器
            _dashTimer = Core._stats.DashDuration; // 假设你在 Stats 里加了这个变量
            // 3. §11：冲刺起步技能效果（已解锁 Dash 的碎片/残影升级时生成；未解锁则空操作）
            player.skillManager?.dash?.OnStartEffect();
            // 4. 冲刺拖影（视觉，每次冲刺都放；对齐教程 DoImageEchoEffect）
            player.GetComponent<Entity_VFX>()?.DoImageEchoEffect(Core._stats.DashDuration);
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            _dashTimer -= Time.deltaTime;

            // --- 退出条件 ---
            if (_dashTimer <= 0)
            {
                if (Core.IsGrounded)
                    stateMachine.ChangeState(player.idleState);
                else
                    stateMachine.ChangeState(player.jumpState);
            }

            // 可选：允许在冲刺结束前跳跃取消冲刺（Dash Jump）
            if (Core.JumpPressed)
            {
                stateMachine.ChangeState(player.jumpState);
            }

            if (Core.IsWallSliding)
            {
                if (Core.IsGrounded)
                    stateMachine.ChangeState(player.idleState);
                else stateMachine.ChangeState(player.wallSlideState);
            }
        }

        public override void Exit()
        {
            base.Exit();
            // §11：冲刺落点技能效果（仅 ...AndArrival 升级会触发；未解锁则空操作）
            player.skillManager?.dash?.OnEndEffect();
            // 1. 关闭冲刺标记并开始冷却
            Core.StopDashEffect();
            // 3. 关键：重置刚体速度，防止冲刺的巨大惯性带入下一个状态
            // 这样玩家在冲刺结束后会有一个自然的停顿或回落，而不是飞出去
            Core.SetRigidbodyVelocity(0, 0);
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            // --- 核心物理 ---
            // 在 Dash 状态下，我们 *不* 调用 HandleGravity 或 HandleDirection。
            // 我们只调用 PerformDash，强制角色以固定速度直线飞行。
            Core.PerformDash();
        }
    }
}
