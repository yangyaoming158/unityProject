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
        public Player_SwordThrowState swordThrowState { get; private set; }  // §12 投剑瞄准态
        public Player_DomainState domainState { get; private set; }          // §12 领域升空态
        #endregion

        #region Core Components
        // --- 新增：持有核心组件的引用 ---
        public PlayerController CoreController { get; private set; }
        public AnimatorController AnimController { get; private set; }
        public Player_SkillManager skillManager { get; private set; }  // §11 技能中枢（挂在 Player 根上）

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

        [Header("Domain Expansion (§12)")]
        [Tooltip("领域升空态的上升速度")]
        public float riseSpeed = 6f;
        [Tooltip("领域升空态的最大上升高度（撞顶则留 1 单位余量）")]
        public float riseMaxDistance = 2f;

        [Header("Interaction (§14)")]
        [Tooltip("与 NPC 交互的检测半径（玩家按 W/↑ 时在此半径内找最近的可交互对象）")]
        public float interactRadius = 1.5f;

        protected override void Awake()
        {
            base.Awake();
            // --- 新增：获取核心组件 ---
            CoreController = GetComponent<PlayerController>();
            AnimController = GetComponentInChildren<AnimatorController>();
            skillManager = GetComponent<Player_SkillManager>();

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
            swordThrowState = new Player_SwordThrowState(this, stateMachine, AnimParam.SwordThrow);
            domainState = new Player_DomainState(this, stateMachine, AnimParam.Domain);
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

            // §11：R 键施放时间碎片技能（未解锁/冷却中时 TryUseSkill 内部自判，空操作）
            if (CoreController.SkillCastPressed)
                skillManager?.shard?.TryUseSkill();

            // §12：E 键施放时间残影（未解锁/冷却中时 TryUseSkill 内部自判，空操作）
            if (CoreController.SpellCastPressed)
                skillManager?.timeEcho?.TryUseSkill();

            // §12：Q 键进入投剑瞄准态（已有飞剑/未解锁/冷却时 CanUseSkill 内部自判并召回飞剑）
            if (CoreController.SwordAimPressed
                && skillManager != null && skillManager.swordThrow != null
                && skillManager.swordThrow.CanUseSkill())
                stateMachine.ChangeState(swordThrowState);

            // §12：F 键释放领域展开（瞬发减速档内部直接生成领域；刷屏档经 EnterDomainState 进升空态）
            if (CoreController.DomainCastPressed)
                skillManager?.domainExpansion?.TryUseSkill();

            // §14：W/↑ 与最近的 NPC（铁匠/商人）交互
            if (CoreController.InteractPressed)
                TryInteract();
        }

        // §11：技能传送（生命回溯/传送碎片）直接设位置
        public void TeleportPlayer(Vector3 position) => transform.position = position;

        // §12：领域刷屏档（EchoSpam/ShardSpam）由 Skill_DomainExpansion.TryUseSkill 调此进入升空态
        public void EnterDomainState() => stateMachine.ChangeState(domainState);

        // §14：在玩家周围找最近的可交互对象（IInteractable，铁匠/商人 NPC）并触发其 Interact（对齐教程 Player.TryInteract）
        private void TryInteract()
        {
            Collider2D[] around = Physics2D.OverlapCircleAll(transform.position, interactRadius);
            IInteractable closest = null;
            float closestDist = Mathf.Infinity;

            foreach (var col in around)
            {
                IInteractable interactable = col.GetComponent<IInteractable>();
                if (interactable == null) continue;

                float dist = Vector2.Distance(transform.position, col.transform.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = interactable;
                }
            }

            closest?.Interact();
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

        // 冰冻：压低移动控制器的水平速度倍率 + 减慢动画播放，到时还原（还原经 RestoreSpeed，
        // 供 StopSlowDown 提前打断时复用——见 Entity.StopSlowDown）
        private float _slowOriginalAnimSpeed = 1f;
        protected override void ApplySlowMultiplier(float slowMultiplier)
        {
            float speedMult = 1f - slowMultiplier;
            _slowOriginalAnimSpeed = animator != null ? animator.speed : 1f;

            if (CoreController != null) CoreController.MoveSpeedMultiplier = speedMult;
            if (animator != null) animator.speed = _slowOriginalAnimSpeed * speedMult;
        }

        protected override IEnumerator SlowDownEntityCo(float duration, float slowMultiplier)
        {
            ApplySlowMultiplier(slowMultiplier);
            yield return new WaitForSeconds(duration);
            RestoreSpeed();
        }

        protected override void RestoreSpeed()
        {
            if (CoreController != null) CoreController.MoveSpeedMultiplier = 1f;
            if (animator != null) animator.speed = _slowOriginalAnimSpeed;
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
