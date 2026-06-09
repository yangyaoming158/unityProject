using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 旋转剑：飞到最大距离后停在原地，按 attacksPerSecond 持续对范围造成伤害（电锯式），
    /// 持续 maxSpinDuration 后召回。对齐教程 SkillObject_SwordSpin。
    /// </summary>
    public class SkillObject_SwordSpin : SkillObject_Sword
    {
        private int maxDistance;
        private float attacksPerSecond;
        private float attackTimer;

        public override void SetupSword(Skill_SwordThrow swordManager, Vector2 direction)
        {
            base.SetupSword(swordManager, direction);
            anim?.SetTrigger("spin");

            maxDistance = swordManager.maxDistance;
            attacksPerSecond = swordManager.attacksPerSecond;

            Invoke(nameof(GetSwordBackToPlayer), swordManager.maxSpinDuration);
        }

        protected override void Update()
        {
            HandleAttack();
            HandleStopping();
            HandleComeback();
        }

        private void HandleStopping()
        {
            if (playerTransform == null) return;
            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            if (distanceToPlayer > maxDistance && rb != null && rb.simulated)
                rb.simulated = false;
        }

        private void HandleAttack()
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer < 0)
            {
                DamageEnemiesInRadius(transform, 1f);
                attackTimer = attacksPerSecond > 0 ? 1f / attacksPerSecond : 0.2f;
            }
        }

        protected override void OnTriggerEnter2D(Collider2D collision)
        {
            if (!BlocksSword(collision)) return;
            if (rb != null) rb.simulated = false;
        }
    }
}
