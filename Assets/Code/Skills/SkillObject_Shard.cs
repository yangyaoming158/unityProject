using System;
using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 时间碎片实体：可静止待爆 / 飞向最近敌人；计时到、被敌人碰到、或被技能强制时 <see cref="Explode"/>
    /// （半径伤害 + 爆炸 VFX 按主元素染色 + 触发 OnExplode）。由 <see cref="Skill_Shard"/> 创建并配置。
    /// 对齐教程 SkillObject_Shard。
    /// </summary>
    public class SkillObject_Shard : SkillObject_Base
    {
        public event Action OnExplode;
        private Skill_Shard shardManager;

        [SerializeField] private GameObject vfxPrefab;   // 爆炸特效（可空）

        private Transform target;
        private float speed;

        private void Update()
        {
            if (target == null) return;
            transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
        }

        public void MoveTowardsClosestTarget(float speed)
        {
            target = FindClosestTarget();
            this.speed = speed;
        }

        public void SetupShard(Skill_Shard shardManager)
        {
            this.shardManager = shardManager;
            playerStats = shardManager.player != null ? shardManager.player.Stats : null;
            damageScaleData = shardManager.damageScaleData;

            Invoke(nameof(Explode), shardManager.GetDetonateTime());
        }

        public void SetupShard(Skill_Shard shardManager, float detonationTime, bool canMove, float shardSpeed)
        {
            this.shardManager = shardManager;
            playerStats = shardManager.player != null ? shardManager.player.Stats : null;
            damageScaleData = shardManager.damageScaleData;

            Invoke(nameof(Explode), detonationTime);
            if (canMove) MoveTowardsClosestTarget(shardSpeed);
        }

        public void Explode()
        {
            DamageEnemiesInRadius(transform, checkRadius);

            if (vfxPrefab != null)
            {
                var vfx = Instantiate(vfxPrefab, transform.position, Quaternion.identity);
                var sr = vfx.GetComponentInChildren<SpriteRenderer>();
                var playerVfx = shardManager != null && shardManager.player != null
                    ? shardManager.player.GetComponent<Entity_VFX>() : null;
                if (sr != null && playerVfx != null)
                    sr.color = playerVfx.GetElementColor(usedElement);
            }

            OnExplode?.Invoke();
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.GetComponent<Game.Enemy.Enemy>() == null) return;
            Explode();
        }
    }
}
