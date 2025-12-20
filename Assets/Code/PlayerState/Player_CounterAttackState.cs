using UnityEngine;

public class Player_CounterAttackState : PlayerState
{
    private Player_Combat player_Combat;
    private bool counterSomebody;
    public Player_CounterAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
        player_Combat = player.GetComponent<Player_Combat>();
    }
    public override void Enter()
    {
        base.Enter();
        stateTimer = player_Combat.GetCounterDuration();
        counterSomebody = player_Combat.CounterAttackPerformed();
        animator.SetBool("CounterAttackPerform", counterSomebody);
        player.CoreController.SetRigidbodyVelocity(0, 0);
    }
    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if(triggerCalled)
            stateMachine.ChangeState(player.idleState);

        if (stateTimer < 0 && counterSomebody==false)
            stateMachine.ChangeState(player.idleState);
    }
    public override void Exit()
    {
        base.Exit();
        // 退出状态时清理参数，这一步很重要
        animator.SetBool("CounterAttackPerform", false);
    }
}
