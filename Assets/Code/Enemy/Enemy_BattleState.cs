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

            // 锁定的目标已失效（典型：作为诱饵的时间残影被销毁，Unity 中已销毁对象表现为 == null）：
            // 重新检测目标，找不到就回巡逻。否则 DirectionToPlayer 返回 0 → 敌人原地卡死、反复播 idle，
            // 且 battle 不退出就不会在 Enter 重新取目标，连受击都无法解除（见 Enemy.TryEnterBattleState）。
            if (_player == null)
            {
                _player = enemy.GetPlayerReference();
                if (_player == null)
                {
                    stateMachine.ChangeState(enemy.idleState);
                    return;
                }
            }

            // 残影抢仇恨：战斗中持续重选最近的 Player-Tag 目标（玩家或残影），带距离滞后防横跳
            RetargetNearest();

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

        // 残影抢仇恨：新目标需比当前目标近至少这么多（世界单位）才切换，避免两个目标距离接近时来回横跳
        private const float SwitchHysteresis = 1.5f;

        // 在战斗中持续重选最近的 Player-Tag 目标（真玩家或时间残影诱饵），让残影能在战斗里抢走仇恨。
        private void RetargetNearest()
        {
            Transform nearest = enemy.Core.FindNearestPlayerTarget();
            if (nearest == null || nearest == _player) return;

            float curDist = _player != null ? Vector2.Distance(enemy.transform.position, _player.position) : float.MaxValue;
            float newDist = Vector2.Distance(enemy.transform.position, nearest.position);

            if (newDist < curDist - SwitchHysteresis)
            {
                _player = nearest;
                enemy.SetBattleTarget(nearest); // 同步 enemy.player，保持引用一致（失效重检时也用它）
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
