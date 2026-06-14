using UnityEngine;
using Game.Core;

namespace Game.Player
{
    /// <summary>
    /// 投剑瞄准态：站定不动，朝鼠标方向预测抛物线（显示轨迹点）；左键或松开 Q 确认投出，
    /// 投出后回到 idle。对齐教程 Player_SwordThrowState（改用本项目旧版输入 + 手写 FSM）。
    /// </summary>
    public class Player_SwordThrowState : PlayerState
    {
        private bool thrown;

        public Player_SwordThrowState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            thrown = false;
            stateTimer = 2f; // 安全网：确认输入丢失也能自动退出
            player.skillManager?.swordThrow?.EnableDots(true);
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            var sword = player.skillManager?.swordThrow;
            if (sword == null)
            {
                stateMachine.ChangeState(player.idleState);
                return;
            }

            Vector2 dir = DirectionToAim();

            // 站定瞄准：朝鼠标翻转、刷新轨迹（速度/重力在 PhysicsUpdate 处理）
            FaceAim(dir.x);
            sword.PredictTrajectory(dir);

            if (!thrown && Core.SwordThrowConfirmPressed)
            {
                sword.ConfirmTrajectory(dir);
                sword.EnableDots(false);
                sword.ThrowSword();
                thrown = true;
                stateMachine.ChangeState(player.idleState);
                return;
            }

            if (stateTimer < 0)
                stateMachine.ChangeState(player.idleState);
        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();

            // 站定瞄准：清水平速度，但仍施加本项目的手动重力 —— 否则空中瞄准会保留起跳速度、
            // 零重力一路飙升到跳不到的高度（投剑 bug 根因）。先把水平速度清零并同步 _frameVelocity，
            // 再走重力，使空中瞄准自然走抛物线下落。
            Core.SetRigidbodyVelocity(0, Core.Rb.linearVelocity.y);
            Core.HandleGravity();
            Core.ApplyMovement();
        }

        public override void Exit()
        {
            base.Exit();
            player.skillManager?.swordThrow?.EnableDots(false);
        }

        private Vector2 DirectionToAim()
        {
            Vector2 playerPos = player.transform.position;
            Vector2 dir = Core.AimWorldPosition - playerPos;
            return dir.sqrMagnitude > 0.0001f ? dir.normalized : new Vector2(Core.FacingDirection, 0);
        }

        private void FaceAim(float dirX)
        {
            if (dirX == 0) return;
            int wanted = dirX > 0 ? 1 : -1;
            if (wanted != Core.FacingDirection)
                Core.Flip();
        }
    }
}
