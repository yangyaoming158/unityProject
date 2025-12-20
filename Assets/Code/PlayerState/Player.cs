using System;
using System.Collections;
using UnityEngine;

public class Player : Entity
{
    #region State Machine
    
    public Player_IdleState idleState { get; private set; }
    public Player_MoveState moveState { get; private set; }
    public Player_JumpState jumpState { get; private set; }
    public Player_WallSlideState wallSlideState { get; private set; }
    public Player_WallJumpState wallJumpState { get; private set; }
    public Player_DashState dashState { get; private set; }
    public Player_BasicAttackState basicAttackState { get; private set; }
    public Player_JumpAttackState jumpAttackState { get; private set; }
    public Player_CounterAttackState counterAttackState { get; private set; }
    public Player_DeadState deadState { get; private set; }
    #endregion

    #region Core Components
    // --- 新增：持有核心组件的引用 ---
    public PlayerController CoreController { get; private set; }
    public AnimatorController AnimController { get; private set; }

    #endregion

    #region Events
    public static event Action OnPlayerDeath;
    #endregion

    [Header("Attack Details")]
    public Vector2[] attackVelocity;
    public Vector2 jumpAttackVelocity;
    public float attackVelocityDuration = .1f;
    public float comboResetTime = 1;
    private Coroutine queueAttackCo;

    protected override void Awake()
    {
        base.Awake();
        // --- 新增：获取核心组件 ---
        CoreController = GetComponent<PlayerController>();
        AnimController = GetComponentInChildren<AnimatorController>();
        

  

        // 初始化所有状态
        idleState = new Player_IdleState(this, stateMachine, "Grounded");
        moveState = new Player_MoveState(this, stateMachine, "Grounded");
        jumpState = new Player_JumpState(this, stateMachine, "Jump");
        wallSlideState = new Player_WallSlideState(this, stateMachine, "WallSlide");
        wallJumpState = new Player_WallJumpState(this, stateMachine, "Jump");
        dashState = new Player_DashState(this, stateMachine, "Dash");
        basicAttackState = new Player_BasicAttackState(this, stateMachine, "BasicAttack");
        jumpAttackState = new Player_JumpAttackState(this, stateMachine, "JumpAttack");
        deadState = new Player_DeadState(this, stateMachine, "Dead");
        counterAttackState = new Player_CounterAttackState(this, stateMachine, "CounterAttack");
    }

   
    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
    }

    protected override void Update()
    {
        base.Update();
        
        // 1. 先让 PlayerController 收集原始输入
        CoreController.GatherInput();
    }

    protected override void FixedUpdate()
    {

        base.FixedUpdate();

    }
    public override void EnterDeath()
    {
        base.EnterDeath();
        OnPlayerDeath?.Invoke();
        stateMachine.ChangeState(deadState);
    }
    public void EnterAttackStateWithDelay()
    {
        if(queueAttackCo!=null)
            StopCoroutine(queueAttackCo);
        queueAttackCo = StartCoroutine(EnterAttackStateWithDelayCo());
    }

    private IEnumerator EnterAttackStateWithDelayCo()
    {
        yield return new WaitForEndOfFrame();
        stateMachine.ChangeState(basicAttackState);
    }
}