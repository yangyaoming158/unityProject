using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_AttackState : EnemyState
    {
        public Enemy_AttackState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            stateTimer = 3f; // safety: exit if attack anim event never fires
            // 假设 DirectionToPlayer() 返回 1 (右)
            // 如果当前速度是向左的 (负数)，说明正在后撤，那就不要归零！
            // 如果当前速度是向右的 (正数)，说明是追击过来的，赶紧停下！

            // 获取朝向 (1 或 -1)
            int facingDir = enemy.Core.FacingDirection;

            // 获取当前水平速度
            float currentVelX = enemy.Core.Rb.linearVelocity.x;

            // 逻辑：如果速度方向和面朝方向相反（说明在后撤），就保留速度。
            // 否则（追击或静止），就归零。
            if (Mathf.Sign(currentVelX) != Mathf.Sign(facingDir) && Mathf.Abs(currentVelX) > 0.1f)
            {
                // 正在后撤中，允许惯性滑动，不设为0
            }
            else
            {
                // 普通追击攻击，原地站定
                enemy.Core.SetVelocity(0, 0);
            }
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();

            if (triggerCalled || stateTimer < 0)
                stateMachine.ChangeState(enemy.battleState);
        }
    }
}
