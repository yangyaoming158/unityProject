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
        #endregion

        private Coroutine _knockbackCo;
        private bool _isKnock;
        public bool isKnock=>_isKnock;
        protected virtual void Awake()
        {
            // --- 新增：获取核心组件 ---
            Rb = GetComponent<Rigidbody2D>();
            animator = GetComponentInChildren<Animator>();
            Stats = GetComponent<Entity_Stats>();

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
    }
}
