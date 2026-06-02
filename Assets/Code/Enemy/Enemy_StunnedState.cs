using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_StunnedState : EnemyState
    {
        public Enemy_StunnedState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();
            enemy.EnableCounterWindow(false);
            stateTimer = enemy.stunnedDuration;
            enemy.Core.Rb.linearVelocity =
                new Vector2(enemy.stunnedVelocity.x * -enemy.Core.FacingDirection, enemy.stunnedVelocity.y);
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (stateTimer < 0)
                stateMachine.ChangeState(enemy.idleState);
        }
    }
}
