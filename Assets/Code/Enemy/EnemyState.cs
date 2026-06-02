using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class EnemyState : EntityState
    {
        protected Enemy enemy;
        public EnemyState(Enemy enemy,StateMachine stateMachine, string stateName) : base(stateMachine, stateName)
        {
            this.enemy = enemy;
            animator = enemy.animator;
        }
        public override void UpdateAnimParameters()
        {
            base.UpdateAnimParameters();
            float battleAnimSpeedMultipiler = enemy.battleMoveSpeed / enemy.moveSpeed;
            animator.SetFloat(AnimParam.BattleSpeedAnimMultip, battleAnimSpeedMultipiler);
            animator.SetFloat(AnimParam.MoveSpeedAnimMultip, enemy.moveSpeedAnimMultip);
            animator.SetFloat(AnimParam.XVelocity, enemy.Core.Rb.linearVelocity.x);
        }
    }
}
