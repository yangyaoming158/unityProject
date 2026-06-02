using UnityEngine;

namespace Game.Core
{
    public class EntityState
    {
        protected StateMachine stateMachine;
        protected string stateName;
        protected bool triggerCalled;
        protected Animator animator;
        protected float stateTimer = 1;

        public EntityState(StateMachine stateMachine,string stateName)
        {
            this.stateMachine = stateMachine;
            this.stateName = stateName;
        }
        public virtual void Enter()
        {
            animator.SetBool(stateName, true);
            triggerCalled = false;
        }

        // 我们将 Update 分成处理输入和处理逻辑两部分，更清晰
        public virtual void HandleInput()
        {

        }

        public void CallAnimationTrigger()
        {
            triggerCalled = true;
        }

        public virtual void LogicUpdate()
        {
            stateTimer -= Time.deltaTime;
            UpdateAnimParameters();
        }

        // --- 新增：用于处理物理逻辑的方法 ---
        public virtual void PhysicsUpdate() { }

        public virtual void Exit()
        {
            animator.SetBool(stateName, false);

        }
        public virtual void UpdateAnimParameters()
        {

        }
    }
}
