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

        protected virtual void Update()
        {
            if (rb != null) transform.right = rb.linearVelocity;
            HandleComeback();
        }

        public virtual void SetupSword(Skill_SwordThrow swordManager, Vector2 direction)
        {
            if (rb != null) rb.linearVelocity = direction;

            this.swordManager = swordManager;
            playerTransform = swordManager.transform.root;
            playerStats = swordManager.player != null ? swordManager.player.Stats : null;
            damageScaleData = swordManager.damageScaleData;
        }

        public void GetSwordBackToPlayer() => shouldComeback = true;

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
            StopSword(collision);
            DamageEnemiesInRadius(transform, 1f);
        }

        protected void StopSword(Collider2D collision)
        {
            if (rb != null) rb.simulated = false;
            transform.parent = collision.transform;
        }
    }
}
