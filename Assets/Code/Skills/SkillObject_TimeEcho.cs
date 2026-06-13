using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 时间残影实体：玩家的临时分身。存活期间面向最近敌人站定，由动画事件触发攻击；存活时间到（或被
    /// 打死）则 <see cref="HandleDeath"/>——化精灵飞回玩家（治疗/净化/减 CD）或直接销毁。攻击命中可按
    /// 概率再生成一个残影。自身血量走 <see cref="SkillObject_Health"/>。对齐教程 SkillObject_TimeEcho。
    /// </summary>
    public class SkillObject_TimeEcho : SkillObject_Base
    {
        [SerializeField] private float wispMoveSpeed = 15f;
        [SerializeField] private GameObject onDeathVfx;
        [Tooltip("残影站定的踩地判定层（踩到地面才清水平惯性）")]
        [SerializeField] private LayerMask whatIsGround;

        private bool shouldMoveToPlayer;
        private Transform playerTransform;
        private Skill_TimeEcho echoManager;
        private TrailRenderer wispTrail;
        private Entity_Health playerHealth;
        private SkillObject_Health echoHealth;
        private Game.Player.Player_SkillManager skillManager;
        private Entity_StatusHandler statusHandler;

        public int maxAttacks { get; private set; }

        public void SetupEcho(Skill_TimeEcho echoManager)
        {
            this.echoManager = echoManager;

            playerStats = echoManager.player != null ? echoManager.player.Stats : null;
            damageScaleData = echoManager.damageScaleData;
            maxAttacks = echoManager.GetMaxAttacks();
            playerTransform = echoManager.player != null ? echoManager.player.transform : null;
            playerHealth = echoManager.player != null ? echoManager.player.GetComponent<Entity_Health>() : null;
            statusHandler = echoManager.player != null ? echoManager.player.GetComponent<Entity_StatusHandler>() : null;
            skillManager = echoManager.skillManager;

            echoHealth = GetComponent<SkillObject_Health>();
            wispTrail = GetComponentInChildren<TrailRenderer>(true);
            if (wispTrail != null) wispTrail.gameObject.SetActive(false);

            // 残影与玩家同在 Player 层（让敌人能侦测/攻击它 → 驱动治疗精灵承伤结算），但忽略与玩家
            // 本体的物理碰撞，避免出生时把玩家顶开（与地面/敌人的碰撞不受影响）。
            var myCol = GetComponent<Collider2D>();
            var playerCol = echoManager.player != null ? echoManager.player.GetComponent<Collider2D>() : null;
            if (myCol != null && playerCol != null) Physics2D.IgnoreCollision(myCol, playerCol);

            Invoke(nameof(HandleDeath), echoManager.GetEchoDuration());
            FlipToTarget();

            if (anim != null) anim.SetBool(AnimParam.CanAttack, maxAttacks > 0);
        }

        private void Update()
        {
            if (shouldMoveToPlayer)
            {
                HandleWispMovement();
            }
            else
            {
                if (anim != null && rb != null) anim.SetFloat(AnimParam.EchoYVelocity, rb.linearVelocity.y);
                StopHorizontalMovement();
            }
        }

        // 残影站定：踩到地面时清掉水平速度（避免出生惯性滑走），保留重力下落
        private void StopHorizontalMovement()
        {
            if (rb == null) return;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 1.5f, whatIsGround);
            if (hit.collider != null)
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        // 面向最近的敌人（残影默认朝右；目标在左侧则绕 Y 翻 180）
        private void FlipToTarget()
        {
            Transform target = FindClosestTarget();
            if (target != null && target.position.x < transform.position.x)
                transform.Rotate(0, 180, 0);
        }

        // 由动画事件（SkillObject_AnimationTriggers.AttackTrigger）调用：范围伤害 + 命中后按概率再生成残影
        public void PerformAttack()
        {
            DamageEnemiesInRadius(targetCheck != null ? targetCheck : transform, checkRadius);

            if (!targetGotHit || lastTarget == null) return;

            if (Random.value < echoManager.GetDuplicateChance())
            {
                float xOffset = transform.position.x < lastTarget.position.x ? 1f : -1f;
                echoManager.CreateTimeEcho(lastTarget.position + new Vector3(xOffset, 0));
            }
        }

        // 存活时间到 / 被打死：放死亡 VFX，按升级档化精灵或直接销毁。两条触发路径用 CancelInvoke 去重。
        public void HandleDeath()
        {
            CancelInvoke(nameof(HandleDeath));
            if (onDeathVfx != null) Instantiate(onDeathVfx, transform.position, Quaternion.identity);

            if (echoManager.ShouldBeWisp())
                TurnIntoWisp();
            else
                Destroy(gameObject);
        }

        private void TurnIntoWisp()
        {
            shouldMoveToPlayer = true;
            if (anim != null) anim.gameObject.SetActive(false); // 关角色精灵（动画在子物体上）
            if (wispTrail != null) wispTrail.gameObject.SetActive(true);
            if (rb != null) rb.simulated = false;
        }

        private void HandleWispMovement()
        {
            if (playerTransform == null) { Destroy(gameObject); return; }

            transform.position = Vector2.MoveTowards(transform.position, playerTransform.position, wispMoveSpeed * Time.deltaTime);

            if (Vector2.Distance(transform.position, playerTransform.position) < .5f)
            {
                HandlePlayerTouch();
                Destroy(gameObject);
            }
        }

        // 精灵触到玩家：按残影承伤回血 + 减所有技能 CD + （净化档）清玩家负面状态
        private void HandlePlayerTouch()
        {
            if (playerHealth != null && echoHealth != null)
            {
                float healAmount = echoHealth.lastDamageTaken * echoManager.GetPercentOfDamageHealed();
                if (healAmount > 0f) playerHealth.IncreaseHealth(healAmount);
            }

            float cdReduce = echoManager.GetCooldownReduceInSeconds();
            if (cdReduce > 0f) skillManager?.ReduceAllSkillCooldownBy(cdReduce);

            if (echoManager.CanRemoveNegativeEffects())
                statusHandler?.RemoveAllNegativeEffects();
        }
    }
}
