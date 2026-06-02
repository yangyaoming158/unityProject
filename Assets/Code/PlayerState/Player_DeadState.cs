using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_DeadState : PlayerState
    {
        public Player_DeadState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            player.CoreController.Rb.simulated = false;
        }
        // 关键修改：重写 HandleInput
        public override void HandleInput()
        {
            // 1. 绝对不要调用 base.HandleInput();
            //    因为 base.HandleInput() 里写了 "按 Shift 变 DashState"。

            // 2. 这里留空，或者只写一些允许在死亡时做的操作（比如按 ESC 调出菜单）
        }
    }
}
