using System.Collections;
using UnityEngine;

namespace Game.Core
{
    public class Entity : MonoBehaviour
    {
        #region State Machine
        protected StateMachine stateMachine;

        #endregion

        #region Core Components
        // --- 新增：持有核心组件的引用 ---
        public Rigidbody2D Rb { get; private set; }
        public Animator animator { get; private set; }
        // 战斗属性集合（可空：箱子等非战斗实体没有此组件）
        public Entity_Stats Stats { get; private set; }
        // 血量组件（可空）：§13 装备换装保血量百分比 / 消耗品回血直接走它，免到处 GetComponent
        public Entity_Health Health { get; private set; }
        // 攻击组件（可空）：§13 唯一装备被动（造成伤害时回血等）经它订阅 OnDidDamage，与 Stats/Health 平级
        public Entity_Combat Combat { get; private set; }
        #endregion

        private Coroutine _knockbackCo;
        private Coroutine _slowDownCo;
        private bool _isKnock;
        public bool isKnock=>_isKnock;
        protected virtual void Awake()
        {
            // --- 新增：获取核心组件 ---
            Rb = GetComponent<Rigidbody2D>();
            animator = GetComponentInChildren<Animator>();
            Stats = GetComponent<Entity_Stats>();
            Health = GetComponent<Entity_Health>();
            Combat = GetComponent<Entity_Combat>();

            // 初始化状态机
            stateMachine = new StateMachine();


        }

        public void CallAnimationTrigger()
        {
            stateMachine.currentState.CallAnimationTrigger();
        }
        protected virtual void Start()
        {

        }

        protected virtual void Update()
        {


            // 防止状态机还没初始化或当前状态为空时报错
            if (stateMachine.currentState != null)
            {
                stateMachine.currentState.HandleInput();
                stateMachine.currentState.LogicUpdate();
            }
        }

        public virtual void EnterDeath()
        {

        }
        protected virtual void FixedUpdate()
        {
            if (stateMachine.currentState != null)
                // 3. 最后让当前状态在 FixedUpdate 中应用物理效果
                stateMachine.currentState.PhysicsUpdate();
        }

        public void ReciveKnockback(Vector2 knockback, float duration)
        {
            if (_knockbackCo != null)
                StopCoroutine(_knockbackCo);
            _knockbackCo=StartCoroutine(KnockbackCo(knockback, duration));
        }
        private IEnumerator KnockbackCo(Vector2 knockback,float duration)
        {
            _isKnock = true;
            Rb.linearVelocity = knockback;
            yield return new WaitForSeconds(duration);
            Rb.linearVelocity = Vector2.zero;
            _isKnock = false;
        }

        // 冰冻减速：基类只管协程句柄，具体减速由 Player/Enemy 重写 SlowDownEntityCo
        // （本项目移动在独立控制器 PlayerController/PhysicCore 上，故由子类各自接钩子）
        public virtual void SlowDownEntity(float duration, float slowMultiplier)
        {
            if (_slowDownCo != null) StopCoroutine(_slowDownCo);
            _slowDownCo = StartCoroutine(SlowDownEntityCo(duration, slowMultiplier));
        }

        // 持续减速（领域内）：hold=true 时立即施加减速倍率但不自动到期，等离开领域调 StopSlowDown 还原；
        // hold=false 等价于定时版。对齐教程 Entity.SlowDownEntity(duration, slow, bool)。
        public virtual void SlowDownEntity(float duration, float slowMultiplier, bool hold)
        {
            if (!hold) { SlowDownEntity(duration, slowMultiplier); return; }
            if (_slowDownCo != null) { StopCoroutine(_slowDownCo); _slowDownCo = null; }
            ApplySlowMultiplier(slowMultiplier);
        }

        // 提前解除减速（净化精灵清状态 / 离开减速领域时用）：停掉计时协程并立即还原速度。
        // 减速协程的还原段在到期才跑，故必须由 RestoreSpeed 钩子显式还原，否则会停在减速态。
        public virtual void StopSlowDown()
        {
            if (_slowDownCo != null) { StopCoroutine(_slowDownCo); _slowDownCo = null; }
            RestoreSpeed();
        }

        protected virtual IEnumerator SlowDownEntityCo(float duration, float slowMultiplier)
        {
            yield return null;
        }

        // 施加减速倍率（不含计时）：定时减速协程与持续减速(hold)共用；子类把移动控制器倍率/动画速度压低。
        protected virtual void ApplySlowMultiplier(float slowMultiplier) { }

        // 还原减速（子类把移动控制器倍率与动画速度复位；基类无移动控制器，空实现）
        protected virtual void RestoreSpeed() { }
    }
}
