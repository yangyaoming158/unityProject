using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 技能生成物（碎片/剑/领域等）的基类：在半径内对敌人施加一次"伤害数据包"
    /// （<see cref="Entity_Stats.GetAttackData"/> → <see cref="IDamagable.TakeDamage"/> + 异常状态）。
    /// 伤害源自创建该物体的玩家属性 × 技能的 <see cref="DamageScaleData"/>。对齐教程 SkillObject_Base。
    /// </summary>
    public class SkillObject_Base : MonoBehaviour
    {
        [SerializeField] protected LayerMask whatIsEnemy;
        [SerializeField] protected Transform targetCheck;
        [SerializeField] protected float checkRadius = 1f;

        protected Entity_Stats playerStats;          // 创建者（玩家）的属性，命中时算伤害
        protected DamageScaleData damageScaleData;    // 本技能的缩放
        protected ElementType usedElement;            // 上次命中使用的主元素（用于爆炸 VFX 染色）

        protected Rigidbody2D rb;                     // §12：投射物（剑等）的刚体；无则为 null
        protected Animator anim;                      // §12：生成物自带动画（旋转剑/残影）；无则为 null

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponentInChildren<Animator>();
        }

        protected void DamageEnemiesInRadius(Transform t, float radius)
        {
            foreach (var target in EnemiesAround(t, radius))
            {
                IDamagable damagable = target.GetComponent<IDamagable>();
                if (damagable == null) continue;

                if (playerStats == null) continue;
                AttackData attackData = playerStats.GetAttackData(damageScaleData);
                var statusHandler = target.GetComponent<Entity_StatusHandler>();

                damagable.TakeDamage(attackData.physicalDamage, attackData.elementalDamage, attackData.element, transform);

                if (attackData.element != ElementType.None && statusHandler != null)
                    statusHandler.ApplyStatusEffect(attackData.element, attackData.effectData);

                usedElement = attackData.element;
            }
        }

        protected Transform FindClosestTarget()
        {
            Transform target = null;
            float closestDistance = Mathf.Infinity;

            foreach (var enemy in EnemiesAround(transform, 10f))
            {
                // 只锁定真正的敌人：箱子(Chest)等也是 IDamagable 且同图层，会被 OverlapCircle 命中，须排除
                if (enemy.GetComponentInParent<Game.Enemy.Enemy>() == null) continue;

                float distance = Vector2.Distance(transform.position, enemy.transform.position);
                if (distance < closestDistance)
                {
                    target = enemy.transform;
                    closestDistance = distance;
                }
            }

            return target;
        }

        protected Collider2D[] EnemiesAround(Transform t, float radius)
            => Physics2D.OverlapCircleAll(t.position, radius, whatIsEnemy);

        protected virtual void OnDrawGizmos()
        {
            if (targetCheck == null) targetCheck = transform;
            Gizmos.DrawWireSphere(targetCheck.position, checkRadius);
        }
    }
}
