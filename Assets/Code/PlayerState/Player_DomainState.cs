using UnityEngine;
using Game.Core;

namespace Game.Player
{
    /// <summary>
    /// 领域升空态（仅 EchoSpam / ShardSpam 两个刷屏档进入）：先向上升空一段距离，到位后悬停，
    /// 期间无敌并每帧驱动 <see cref="Skill_DomainExpansion.DoSpellCasting"/> 刷残影/碎片，时长到落回 idle。
    /// 玩家走自定义运动学控制器（自带重力），故升空/悬停用 <see cref="PlayerController.SetRigidbodyVelocity"/>
    /// 每帧接管速度、并临时把刚体重力归零防悬停下沉；不进入 SlowingDown 瞬发档。
    /// 对齐教程 Player_DomainExpansionState，套本项目手写 FSM + PlayerController。
    /// </summary>
    public class Player_DomainState : PlayerState
    {
        private Entity_Health health;
        private Vector2 originalPosition;
        private float originalGravity;
        private float maxRiseDistance;
        private bool levitating;
        private bool createdDomain;

        public Player_DomainState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
        {
        }

        public override void Enter()
        {
            base.Enter();

            if (health == null) health = player.GetComponent<Entity_Health>();

            originalPosition = player.transform.position;
            originalGravity = Core.Rb.gravityScale;
            maxRiseDistance = GetAvailableRiseDistance();

            levitating = false;
            createdDomain = false;
            stateTimer = 99f;                  // 升空段的兜底；到位 Levitate 后改为领域时长

            Core.Rb.gravityScale = 0f;          // 整个领域态自管速度，关刚体重力防悬停下沉
            health?.SetCanTakeDamage(false);    // 升空失控期间无敌
        }

        public override void PhysicsUpdate()
        {
            if (!levitating)
            {
                Core.SetRigidbodyVelocity(0f, player.riseSpeed); // 匀速升空
                if (Vector2.Distance(originalPosition, player.transform.position) >= maxRiseDistance)
                    Levitate();
            }
            else
            {
                Core.SetRigidbodyVelocity(0f, 0f); // 悬停
            }
        }

        public override void LogicUpdate()
        {
            base.LogicUpdate();
            if (!levitating) return;

            player.skillManager?.domainExpansion?.DoSpellCasting();

            if (stateTimer < 0f)
                stateMachine.ChangeState(player.idleState);
        }

        public override void Exit()
        {
            base.Exit();
            Core.SetRigidbodyVelocity(0f, 0f);
            Core.Rb.gravityScale = originalGravity; // 还原重力，交还控制
            health?.SetCanTakeDamage(true);
        }

        private void Levitate()
        {
            levitating = true;

            var domain = player.skillManager?.domainExpansion;
            stateTimer = domain != null ? domain.GetDomainDuration() : 3f;

            if (!createdDomain)
            {
                createdDomain = true;
                // 以角色为中心展开：升空仅 ~2 单位，领域半径足以从空中覆盖到地面敌人（rise 调大时再回退到地面位）
                domain?.CreateDomain(player.transform.position);
            }
        }

        // 可用升空高度：向上打 ground 层，撞顶则留 1 单位余量，否则用最大升空距离。
        private float GetAvailableRiseDistance()
        {
            RaycastHit2D hit = Physics2D.Raycast(player.transform.position, Vector2.up, player.riseMaxDistance, Core.GroundMask);
            return hit.collider != null ? Mathf.Max(0f, hit.distance - 1f) : player.riseMaxDistance;
        }
    }
}
