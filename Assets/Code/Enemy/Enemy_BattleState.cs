using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
    public class Enemy_BattleState : EnemyState
    {
        private Transform _player;
        private float _lastTimeWasInBattle;
        public Enemy_BattleState(Enemy enemy, StateMachine stateMachine, string stateName) : base(enemy, stateMachine, stateName)
        {
        }
        public override void Enter()
        {
            base.Enter();
            UpdateBattleTime(); // 敌人受到攻击时立刻进入战斗计时
            if (_player==null) // 获取检测到的玩家组件
                _player = enemy.GetPlayerReference();
            if (ShouldRetreat())
            {
                enemy.Core.Rb.linearVelocity =
                    new Vector2(enemy.retreatVelocity.x * -DirectionToPlayer(), enemy.retreatVelocity.y);
                enemy.Core.CheckFlip(DirectionToPlayer());
            }
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (enemy.Core.PlayerDetection())
                UpdateBattleTime();

            if (BattleTimeIsOver())
                stateMachine.ChangeState(enemy.idleState);

            if (WithinAttackRange())
            {
                // 修复点：在切换攻击状态前，确保敌人面朝玩家
                // 即使玩家在背后，这一步也会让敌人瞬间转过来，然后挥刀
                int dir = DirectionToPlayer();
                if (enemy.Core.FacingDirection != dir)
                {
                    enemy.Core.Flip();
                }
                stateMachine.ChangeState(enemy.attackState);
            }
            else
            {
                enemy.Core.SetVelocityX(DirectionToPlayer() * enemy.battleMoveSpeed);
            }
        }

        private bool BattleTimeIsOver()=>Time.time > _lastTimeWasInBattle+enemy.battleTimeDuration;

        private void UpdateBattleTime()
        {
            _lastTimeWasInBattle = Time.time;
        }

        private bool WithinAttackRange() => DistanceToPlayer() < enemy.attackDistance;

        private float DistanceToPlayer()
        {
            if (_player == null)
                return float.MaxValue;

            return Mathf.Abs(_player.position.x - enemy.transform.position.x);
        }

        private int DirectionToPlayer()
        {
            if (_player == null) return 0;

            return _player.position.x> enemy.transform.position.x ? 1 : -1;
        }

        public bool ShouldRetreat()=>DistanceToPlayer() < enemy.minRetreatDistance;
    }
}
