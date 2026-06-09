using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 穿刺剑：穿过 N 个目标后才停（撞到 Ground 层也停）。对齐教程 SkillObject_SwordPeirce。
    /// </summary>
    public class SkillObject_SwordPierce : SkillObject_Sword
    {
        private int amountToPierce;

        public override void SetupSword(Skill_SwordThrow swordManager, Vector2 direction)
        {
            base.SetupSword(swordManager, direction);
            amountToPierce = swordManager.amountToPierce;
        }

        protected override void OnTriggerEnter2D(Collider2D collision)
        {
            if (!BlocksSword(collision)) return;

            // 实体地形（非触发器且非敌人）→ 停；敌人 → 穿刺计数
            bool groundHit = collision.isTrigger == false && collision.GetComponentInParent<Game.Enemy.Enemy>() == null;

            if (amountToPierce <= 0 || groundHit)
            {
                DamageEnemiesInRadius(transform, .3f);
                StopSword(collision);
                return;
            }

            amountToPierce--;
            DamageEnemiesInRadius(transform, .3f);
        }
    }
}
