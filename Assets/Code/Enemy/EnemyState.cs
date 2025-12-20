using UnityEngine;

public class EnemyState : EntityState
{
    protected Enemy enemy;
    protected PhysicCore Core { get; private set; }
    public EnemyState(Enemy enemy,StateMachine stateMachine, string stateName) : base(stateMachine, stateName)
    {
        this.enemy = enemy;
        animator = enemy.animator;
        this.Core = enemy.Core;
    }
    public override void LogicUpdate()
    {
        base.LogicUpdate();
    }
    public override void UpdateAnimParameters()
    {
        base.UpdateAnimParameters();
        float battleAnimSpeedMultipiler = enemy._battleMoveSpeed / enemy.moveSpeed;
        animator.SetFloat("BattleSpeedAnimMultip", battleAnimSpeedMultipiler);
        animator.SetFloat("MoveSpeedAnimMultip", enemy.moveSpeedAnimMultip);
        animator.SetFloat("XVelocity", enemy.Core.RB.linearVelocity.x);
    }
}
