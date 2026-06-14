using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 投出的剑（基类）：按给定速度飞行、朝速度方向；超距或被召回时返回玩家身边；
    /// 触发碰撞时停下并对范围内敌人造成一次伤害（走 <see cref="SkillObject_Base"/> 的统一伤害数据包）。
    /// 穿刺/旋转/弹跳为子类。对齐教程 SkillObject_Sword。
    /// </summary>
    public class SkillObject_Sword : SkillObject_Base
    {
        protected Skill_SwordThrow swordManager;

        protected Transform playerTransform;
        protected bool shouldComeback;
        protected float comebackSpeed = 20f;
        protected float maxAllowedDistance = 25f;

        // 插中目标后【不】把剑挂成目标的子物体：敌人翻转走 localScale.x 符号（镜像），子物体会把"带旋转的剑"
        // 一起镜像成怪角度（从上往下插，敌人一转向剑就歪）。改为记录命中瞬间相对目标的世界偏移 + 世界旋转，
        // 每帧跟随目标位置但锁死自身旋转 → 与敌人朝向翻转彻底解耦。
        private Transform stuckTo;
        private Vector3 stuckOffset;
        private Quaternion stuckRotation;
        private bool stuck;

        protected virtual void Update()
        {
            if (!stuck && rb != null) transform.right = rb.linearVelocity; // 飞行中朝速度方向；插住后锁定朝向
            HandleComeback();
        }

        // 插住后跟随目标移动（LateUpdate 取目标本帧最终位置，减少抖动），但只跟位置、不继承缩放/翻转/旋转。
        protected virtual void LateUpdate()
        {
            if (!stuck) return;
            if (stuckTo == null) { stuck = false; return; } // 目标已销毁（敌人死亡）→ 停止跟随，剑留在原地（仍可 Q 召回）
            transform.position = stuckTo.position + stuckOffset;
            transform.rotation = stuckRotation;
        }

        public virtual void SetupSword(Skill_SwordThrow swordManager, Vector2 direction)
        {
            if (rb != null) rb.linearVelocity = direction;

            this.swordManager = swordManager;
            playerTransform = swordManager.transform.root;
            playerStats = swordManager.player != null ? swordManager.player.Stats : null;
            damageScaleData = swordManager.damageScaleData;
        }

        public void GetSwordBackToPlayer()
        {
            shouldComeback = true;
            stuck = false; // 召回：解除插住，飞回玩家
        }

        protected void HandleComeback()
        {
            if (playerTransform == null) return;

            float distance = Vector2.Distance(transform.position, playerTransform.position);

            if (distance > maxAllowedDistance)
                GetSwordBackToPlayer();

            if (shouldComeback == false) return;

            transform.position = Vector2.MoveTowards(transform.position, playerTransform.position, comebackSpeed * Time.deltaTime);

            if (distance < .5f)
                Destroy(gameObject);
        }

        protected virtual void OnTriggerEnter2D(Collider2D collision)
        {
            if (!BlocksSword(collision)) return;   // 玩家自身/触发体不挡剑，避免出手即卡停
            StopSword(collision);
            DamageEnemiesInRadius(transform, 1f);
        }

        // 只被 敌人 或 实体地形(非触发器) 挡下；玩家与触发体（拾取/边界等）让剑穿过继续飞，
        // 这样剑能走完抛物线、受重力下落、插中敌人/地面才停（修复出手即卡在空中）。
        protected bool BlocksSword(Collider2D collision)
        {
            if (collision.CompareTag("Player")) return false;
            if (collision.GetComponentInParent<Game.Enemy.Enemy>() != null) return true;
            return collision.isTrigger == false;
        }

        protected void StopSword(Collider2D collision)
        {
            if (rb != null) rb.simulated = false;

            // 插入目标：敌人取其根（翻转的就是根 transform）；非敌人(实体地形)用碰到的 transform。
            // 记录世界偏移 + 世界旋转后改为"跟随"，不再 transform.parent（见上方 stuck 字段说明）。
            Transform target = collision.GetComponentInParent<Game.Enemy.Enemy>()?.transform;
            if (target == null) target = collision.transform;

            stuckTo = target;
            stuckOffset = transform.position - target.position;
            stuckRotation = transform.rotation;
            stuck = true;
        }
    }
}
