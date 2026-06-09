using System.Collections.Generic;
using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 弹跳剑：碰到第一目标后在周围敌群间弹射，每次落点造成范围伤害，弹完 bounceCount 次后召回。
    /// 优先弹向"还没弹过"的敌人，全弹过则清空记录重选。对齐教程 SkillObject_SwordBounce。
    /// </summary>
    public class SkillObject_SwordBounce : SkillObject_Sword
    {
        private float bounceSpeed = 15f;
        [SerializeField] private float bounceSearchRadius = 6f;  // 弹跳寻敌半径（原 10 太大，缩小到 6）
        private int bounceCount;

        private Collider2D[] enemyTargets;
        private Transform nextTarget;
        private readonly List<Transform> selectedBefore = new List<Transform>();

        public override void SetupSword(Skill_SwordThrow swordManager, Vector2 direction)
        {
            anim?.SetTrigger("spin");
            base.SetupSword(swordManager, direction);

            bounceSpeed = swordManager.bounceSpeed;
            bounceCount = swordManager.bounceCount;
        }

        protected override void Update()
        {
            HandleComeback();
            HandleBounce();
        }

        private void HandleBounce()
        {
            if (nextTarget == null) return;

            transform.position = Vector2.MoveTowards(transform.position, nextTarget.position, bounceSpeed * Time.deltaTime);

            if (Vector2.Distance(transform.position, nextTarget.position) < .75f)
            {
                DamageEnemiesInRadius(transform, 1f);
                BounceToNextTarget();

                if (bounceCount == 0 || nextTarget == null)
                {
                    nextTarget = null;
                    GetSwordBackToPlayer();
                }
            }
        }

        private void BounceToNextTarget()
        {
            nextTarget = GetNextTarget();
            bounceCount--;
        }

        protected override void OnTriggerEnter2D(Collider2D collision)
        {
            if (!BlocksSword(collision)) return;
            if (enemyTargets == null)
            {
                enemyTargets = EnemiesAround(transform, bounceSearchRadius);
                if (rb != null) rb.simulated = false;
            }

            DamageEnemiesInRadius(transform, 1f);

            if (GetAliveTargets().Count <= 1 || bounceCount == 0)  // 按"真敌人"计数（已排除箱子）
                GetSwordBackToPlayer();
            else
                nextTarget = GetNextTarget();
        }

        private Transform GetNextTarget()
        {
            List<Transform> validTargets = GetValidTargets();
            if (validTargets.Count == 0) return null;

            int randomIndex = Random.Range(0, validTargets.Count);
            Transform next = validTargets[randomIndex];
            selectedBefore.Add(next);
            return next;
        }

        private List<Transform> GetValidTargets()
        {
            List<Transform> validTargets = new List<Transform>();
            List<Transform> aliveTargets = GetAliveTargets();

            foreach (var enemy in aliveTargets)
            {
                if (enemy != null && selectedBefore.Contains(enemy) == false)
                    validTargets.Add(enemy);
            }

            if (validTargets.Count > 0)
                return validTargets;

            selectedBefore.Clear();
            return aliveTargets;
        }

        private List<Transform> GetAliveTargets()
        {
            List<Transform> aliveTargets = new List<Transform>();
            foreach (var enemy in enemyTargets)
            {
                // 只锁真正的敌人：箱子(Chest)等也在敌人层且 IDamagable，须排除（否则剑会锁定到箱子）
                if (enemy != null && enemy.GetComponentInParent<Game.Enemy.Enemy>() != null)
                    aliveTargets.Add(enemy.transform);
            }
            return aliveTargets;
        }
    }
}
