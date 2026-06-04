using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_BasicAttackState : PlayerState
    {

        private float _attackVelocityTimer;
        private float _stateTimer; // 新增：状态计时器
        private bool _comboAttackQueued;

        private const int FirstComboIndex = 1;
        private int _attackDir;
        private int comboIndex = 1;
        private int comboLimit = 3;
        private float lastTimeAttacked;
        public Player_BasicAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
            if (comboLimit != player.attackVelocity.Length)
            {
                comboLimit = player.attackVelocity.Length;
            }
        }

        public override void Enter()
        {
            base.Enter();
            stateTimer = 3f; // safety net if attack anim trigger never fires
            _comboAttackQueued = false;
            _stateTimer = 0; // 进入状态时重置计时器
            ResetComboIndex();

            if(Core.FrameInput.x!=0)
                _attackDir = (int)Core.FrameInput.x;
            else
                _attackDir = Core.FacingDirection;

            // 2. 关键修复：如果攻击方向和当前面朝方向不一致，手动翻转！
            if (_attackDir != Core.FacingDirection)
            {
                Core.Flip(); // 调用 PlayerController 里的 Flip 方法
            }

            animator.SetInteger(AnimParam.BasicAttackIndex, comboIndex);
            SyncAttackSpeed(); // 攻速属性 → 攻击动画速度倍率
            ApplyAttackVelocity();
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate(); 
            _stateTimer += Time.deltaTime; // 累加时间
            if (_stateTimer > player.comboInputWindow && Core.AttackPressed)
            {
                QueueNextAttack();
            }
            if (!triggerCalled && stateTimer < 0)
            {
                stateMachine.ChangeState(player.idleState);
                return;
            }
            if (triggerCalled)
            {
                if (_comboAttackQueued)
                {
                    animator.SetBool(stateName, false);
                    player.EnterAttackStateWithDelay();
                }
                else
                {
                    stateMachine.ChangeState(player.idleState);
                }

            }
        }

        private void QueueNextAttack()
        {
            if(comboIndex<comboLimit) _comboAttackQueued = true;

        }

        public override void PhysicsUpdate()
        {
            base.PhysicsUpdate();
            HandleAttackVelocity();
        }

        public override void Exit()
        {
            base.Exit();
            Core.EndAttackEffect();
            comboIndex++;
            lastTimeAttacked = Time.time;
        }

        private void HandleAttackVelocity()
        {
            _attackVelocityTimer -= Time.deltaTime;
            if (_attackVelocityTimer < 0)
            {
                Core.SetRigidbodyVelocity(0, 0);
            }
        }
        private void ApplyAttackVelocity()
        {
            Vector2 attackVelocity = player.attackVelocity[comboIndex-1];
            _attackVelocityTimer = player.attackVelocityDuration;
            Core.SetRigidbodyVelocity(attackVelocity.x*_attackDir, attackVelocity.y);
        }

        private void ResetComboIndex()
        {
            if (Time.time > lastTimeAttacked+player.comboResetTime)
            {
                comboIndex = FirstComboIndex;
            }
            if (comboIndex > comboLimit)
            {
                comboIndex = FirstComboIndex;
            }
        }
    }
}
