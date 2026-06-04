using System;
using System.Collections;
using UnityEngine;
using Game.Core;
using Game.Movement;

namespace Game.Player
{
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
        public float comboInputWindow = .1f;
        private Coroutine queueAttackCo;

        protected override void Awake()
        {
            base.Awake();
            // --- 新增：获取核心组件 ---
            CoreController = GetComponent<PlayerController>();
            AnimController = GetComponentInChildren<AnimatorController>();

            // 初始化所有状态
            idleState = new Player_IdleState(this, stateMachine, AnimParam.Grounded);
            moveState = new Player_MoveState(this, stateMachine, AnimParam.Grounded);
            jumpState = new Player_JumpState(this, stateMachine, AnimParam.Jump);
            wallSlideState = new Player_WallSlideState(this, stateMachine, AnimParam.WallSlide);
            wallJumpState = new Player_WallJumpState(this, stateMachine, AnimParam.Jump);
            dashState = new Player_DashState(this, stateMachine, AnimParam.Dash);
            basicAttackState = new Player_BasicAttackState(this, stateMachine, AnimParam.BasicAttack);
            jumpAttackState = new Player_JumpAttackState(this, stateMachine, AnimParam.JumpAttack);
            deadState = new Player_DeadState(this, stateMachine, AnimParam.Dead);
            counterAttackState = new Player_CounterAttackState(this, stateMachine, AnimParam.CounterAttack);
        }

        protected override void Start()
        {
            base.Start();
            stateMachine.Initialize(idleState);
        }

        protected override void Update()
        {
            CoreController.GatherInput(); // gather input before states read it (same-frame)
            base.Update();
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
            stateMachine.SwitchOffStateMachine();
        }

        // 冰冻：压低移动控制器的水平速度倍率 + 减慢动画播放，到时还原
        protected override IEnumerator SlowDownEntityCo(float duration, float slowMultiplier)
        {
            float speedMult = 1f - slowMultiplier;
            float originalAnimSpeed = animator != null ? animator.speed : 1f;

            if (CoreController != null) CoreController.MoveSpeedMultiplier = speedMult;
            if (animator != null) animator.speed = originalAnimSpeed * speedMult;

            yield return new WaitForSeconds(duration);

            if (CoreController != null) CoreController.MoveSpeedMultiplier = 1f;
            if (animator != null) animator.speed = originalAnimSpeed;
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
}
