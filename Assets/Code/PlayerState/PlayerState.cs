using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public abstract class PlayerState:EntityState
    {
        protected Player player;

        // --- 新增：持有对 PlayerController 的便捷引用 ---
        protected PlayerController Core => player.CoreController;

        public PlayerState(Player player, StateMachine stateMachine, string stateName):base(stateMachine,stateName)
        {
            this.player = player;

            this.animator = player.animator;
        }

        // 我们将 Update 分成处理输入和处理逻辑两部分，更清晰
        public override void HandleInput() {
            base.HandleInput();

            if (Core.DashPressed && Core.CanDash)
            {
                stateMachine.ChangeState(player.dashState);
            }
        }

        // 把攻速属性同步到攻击动画的速度倍率参数（attackSpeed=1 时无变化）。攻击状态 Enter 时调用。
        protected void SyncAttackSpeed()
        {
            float atkSpeed = player.Stats != null ? player.Stats.GetAttackSpeed() : 1f;
            animator.SetFloat(AnimParam.AttackSpeedMultiplier, atkSpeed);
        }

    }
}
