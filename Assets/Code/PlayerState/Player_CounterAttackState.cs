using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
    public class Player_CounterAttackState : PlayerState
    {
        private Player_Combat player_Combat;
        private bool counterSomebody;
        private float _animSafety;
        public Player_CounterAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
            player_Combat = player.GetComponent<Player_Combat>();
        }
        public override void Enter()
        {
            base.Enter();
            _animSafety = 3f; // safety net if counter-hit anim trigger never fires
            stateTimer = player_Combat.GetCounterDuration();
            counterSomebody = player_Combat.CounterAttackPerformed();
            animator.SetBool(AnimParam.CounterAttackPerform, counterSomebody);
            player.CoreController.SetRigidbodyVelocity(0, 0);
        }
        public override void LogicUpdate()
        {
            base.LogicUpdate();

            _animSafety -= Time.deltaTime;
            if (_animSafety < 0)
                stateMachine.ChangeState(player.idleState);

            if(triggerCalled)
                stateMachine.ChangeState(player.idleState);

            if (stateTimer < 0 && counterSomebody==false)
                stateMachine.ChangeState(player.idleState);
        }
        public override void Exit()
        {
            base.Exit();
            // 退出状态时清理参数，这一步很重要
            animator.SetBool(AnimParam.CounterAttackPerform, false);
        }
    }
}
