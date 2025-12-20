using UnityEngine;

public class EnemySkeleton : Enemy,ICounterable
{
    public bool CanBeCounter { get => canBeStunned; }

    protected override void Awake()
    {
        base.Awake();

        idleState = new Enemy_IdleState(this, stateMachine, "Idle");
        moveState = new Enemy_MoveState(this, stateMachine, "Move");
        attackState = new Enemy_AttackState(this, stateMachine, "Attack");
        battleState = new Enemy_BattleState(this, stateMachine, "Battle");
        deadState = new Enemy_DeadState(this, stateMachine, "Dead");
        stunnedState = new Enemy_StunnedState(this, stateMachine, "Stunned");
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
    }



    public void HandleCounter()
    {
        if(CanBeCounter is false)
            return;
        stateMachine.ChangeState(stunnedState);
    }


}
