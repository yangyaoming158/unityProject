using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_GroundedState : EnemyState
    {
        public Enemy_GroundedState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }
        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (enemy.Core.PlayerDetection())
                stateMachine.ChangeState(enemy.battleState);
        }
    }
}
