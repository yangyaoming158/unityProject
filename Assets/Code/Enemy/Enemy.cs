using System.Collections;
using UnityEngine;
using Game.Core;
using Game.Movement;
using Game.Player;

namespace Game.Enemy
{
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

        [Header("Stats")]
        [SerializeField] private EnemyStats _stats;
        protected bool canBeStunned;

        // 数值统一由 EnemyStats(ScriptableObject) 提供，便于多敌人共享与集中调参（对齐玩家的 ScriptableStats）
        public float idleTime => _stats.idleTime;
        public float moveSpeed => _stats.moveSpeed;
        public float moveSpeedAnimMultip => _stats.moveSpeedAnimMultip;
        public float stunnedDuration => _stats.stunnedDuration;
        public Vector2 stunnedVelocity => _stats.stunnedVelocity;
        public float battleMoveSpeed => _stats.battleMoveSpeed;
        public float attackDistance => _stats.attackDistance;
        public float battleTimeDuration => _stats.battleTimeDuration;
        public float minRetreatDistance => _stats.minRetreatDistance;
        public Vector2 retreatVelocity => _stats.retreatVelocity;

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

        // 残影抢仇恨：战斗中重选最近目标时更新锁定的 player 引用（由 Enemy_BattleState 调用）
        public void SetBattleTarget(Transform target) => player = target;

        public override void EnterDeath()
        {
            // 死亡前先解除任何减速（领域 hold 减速 / 冰冻）：否则 animator.speed 被压到 0（领域刷屏档 100% 减速）
            // 会把死亡动画冻住，直到领域结束 StopSlowDown 还原才补播——并非预期。死亡即还原 → 死亡动画即时播放。
            StopSlowDown();
            base.EnterDeath();
            stateMachine.ChangeState(deadState);
            stateMachine.SwitchOffStateMachine();

            // §14-C5 掉落：有掉落管理器的敌人死亡时按稀有度掷骰产出掉落物（无则安静跳过）
            GetComponent<Entity_DropManager>()?.DropItems();
        }

        // 冰冻：压低 PhysicCore 的水平速度倍率 + 减慢动画播放，到时还原（还原经 RestoreSpeed，
        // 供 StopSlowDown 提前打断时复用——见 Entity.StopSlowDown）
        private float _slowOriginalAnimSpeed = 1f;
        protected override void ApplySlowMultiplier(float slowMultiplier)
        {
            float speedMult = 1f - slowMultiplier;
            _slowOriginalAnimSpeed = animator != null ? animator.speed : 1f;

            if (Core != null) Core.SlowMultiplier = speedMult;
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
            if (Core != null) Core.SlowMultiplier = 1f;
            if (animator != null) animator.speed = _slowOriginalAnimSpeed;
        }
        protected override void Awake()
        {
            base.Awake();
            Core = GetComponent<PhysicCore>();
            if (Core == null) Debug.LogError("Enemy 物体上缺少 PhysicCore 组件！");

            // 取消敌人之间的物理碰撞：两个相向移动的敌人（一个巡逻、一个冲向玩家）会顶在一起原地抖动，
            // 互相穿过更顺滑。只关闭 同层 自碰撞；玩家攻击/技能锁敌走 OverlapCircle 层掩码、敌×地/敌×玩家
            // 为不同层对，均不受影响（全局开关，幂等，每个敌人调用一次无害）。
            Physics2D.IgnoreLayerCollision(gameObject.layer, gameObject.layer, true);

            BuildStates();
        }

        // 子类在此构造各自的状态实例（此时 Core / animator / stateMachine 均已就绪）
        protected virtual void BuildStates() { }

        protected override void Update()
        {
            base.Update();

        }

        protected override void FixedUpdate()
        {
            base.FixedUpdate();          // 先让当前状态设好移动速度
            Core?.ApplySeparation();     // 再叠加分离推力，防敌人重叠堆成一个
        }
        private void OnEnable()
        {
            Game.Player.Player.OnPlayerDeath += HandlePlayerDead;
        }
        private void OnDisable()
        {
            Game.Player.Player.OnPlayerDeath -= HandlePlayerDead;
        }
    }
}
