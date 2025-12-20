using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class Enemy : Entity
{

    #region States
    public Enemy_IdleState idleState;
    public Enemy_MoveState moveState;
    public Enemy_AttackState attackState;
    public Enemy_BattleState battleState;
    public Enemy_DeadState deadState;
    public Enemy_StunnedState stunnedState;
    #endregion

    [Header("Movement Details")]
    public float idleTime = 2;
    public float moveSpeed = 1.4f;
    [Range(0,2)]
    public float moveSpeedAnimMultip = 1;

    [Header("EnemyStunned Details")]
    public float stunnedDuration = 1;
    public Vector2 stunnedVelocity = new Vector2(3,2);
    protected bool canBeStunned;

    [Header("EnemyAttack")]
    public float _battleMoveSpeed = 3;
    public float _attackDistance = 2;
    public float _battleTimeDuration = 5;
    public float _minRetreatDistance = 1;
    public Vector2 retreatVelocity;
    

    #region Core Components
    // --- 新增：持有核心组件的引用 ---
    public PhysicCore Core { get; private set; }
    public AnimatorController AnimController { get; private set; }
    public Transform player { get; private set; }

    #endregion

    public void EnableCounterWindow(bool enable)=> canBeStunned = enable;

    private void HandlePlayerDead()
    {
        stateMachine.ChangeState(idleState);
    }
    public void TryEnterBattleState(Transform player)
    {
        if (stateMachine.currentState == battleState || stateMachine.currentState == attackState)
            return;
        this.player = player;
        stateMachine.ChangeState(battleState);
    }

    public Transform GetPlayerReference() // 多种获取玩家Transform组件的方式
    {
        if (player == null) // 射线检测
            player = Core.PlayerDetection().transform;
        return player; // 若无检测则返回空，继续巡逻
        // 若检测到玩家攻击，则直接返回获取到的玩家组件
    }

    public override void EnterDeath()
    {
        base.EnterDeath();
        stateMachine.ChangeState(deadState);
    }
    protected override void Awake()
    {
        base.Awake();
        Core = GetComponent<PhysicCore>();
        if (Core == null) Debug.LogError("Enemy 物体上缺少 PhysicCore 组件！");
    }

    protected override void Update()
    {
        base.Update();
        
    }
    private void OnEnable()
    {
        Player.OnPlayerDeath += HandlePlayerDead;
    }
    private void OnDisable()
    {
        Player.OnPlayerDeath -= HandlePlayerDead;
    }
}
