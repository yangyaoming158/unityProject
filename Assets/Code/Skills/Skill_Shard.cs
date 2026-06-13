using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 时间碎片技能：按当前升级档生成/操控 <see cref="SkillObject_Shard"/>。
    /// 常规爆炸 / 移动(MoveToEnemy) / 多重充能(Multicast) / 传送(Teleport) / 生命回溯(TeleportHpRewind)。
    /// 由 R 键经 Player → <see cref="TryUseSkill"/> 触发；冲刺也可经 <see cref="CreateRawShard"/> 生成。对齐教程 Skill_Shard。
    /// </summary>
    public class Skill_Shard : Skill_Base
    {
        private SkillObject_Shard currentShard;
        private Entity_Health playerHealth;

        [SerializeField] private GameObject shardPrefab;
        [SerializeField] private float detonateTime = 2f;

        [Header("Moving Shard Upgrade")]
        [SerializeField] private float shardSpeed = 7f;

        [Header("Multicast Shard Upgrade")]
        [SerializeField] private int maxCharges = 3;
        [SerializeField] private int currentCharges;
        [SerializeField] private bool isRecharging;

        [Header("Teleport Shard Upgrade")]
        [SerializeField] private float shardExistDuration = 10f;

        [Header("Health Rewind Shard Upgrade")]
        [SerializeField] private float savedHealthPercent;

        protected override void Awake()
        {
            base.Awake();
            currentCharges = maxCharges;
            playerHealth = GetComponentInParent<Entity_Health>();
        }

        public override void TryUseSkill()
        {
            if (CanUseSkill() == false) return;

            if (Unlocked(SkillUpgradeType.Shard)) HandleShardRegular();
            if (Unlocked(SkillUpgradeType.Shard_MoveToEnemy)) HandleShardMoving();
            if (Unlocked(SkillUpgradeType.Shard_Multicast)) HandleShardMulticast();
            if (Unlocked(SkillUpgradeType.Shard_Teleport)) HandleShardTeleport();
            if (Unlocked(SkillUpgradeType.Shard_TeleportHpRewind)) HandleShardHealthRewind();
        }

        // ---- 生命回溯：首次放置碎片并存血量%，再次施放则交换位置并把血量回溯 ----
        private void HandleShardHealthRewind()
        {
            if (currentShard == null)
            {
                CreateShard();
                if (playerHealth != null) savedHealthPercent = playerHealth.GetHealthPercent();
            }
            else
            {
                SwapPlayerAndShard();
                if (playerHealth != null) playerHealth.SetHealthToPercent(savedHealthPercent);
                SetSkillOnCooldown();
            }
        }

        // ---- 传送：首次放置碎片，再次施放则与碎片交换位置 ----
        private void HandleShardTeleport()
        {
            if (currentShard == null)
            {
                CreateShard();
            }
            else
            {
                SwapPlayerAndShard();
                SetSkillOnCooldown();
            }
        }

        private void SwapPlayerAndShard()
        {
            Vector3 shardPosition = currentShard.transform.position;
            Vector3 playerPosition = player.transform.position;

            currentShard.transform.position = playerPosition;
            currentShard.Explode();

            player.TeleportPlayer(shardPosition);
        }

        // ---- 多重施放：消耗充能放出飞向敌人的碎片，按冷却逐个回充 ----
        private void HandleShardMulticast()
        {
            if (currentCharges <= 0) return;

            CreateShard();
            currentShard.MoveTowardsClosestTarget(shardSpeed);
            currentCharges--;

            if (!isRecharging) StartCoroutine(ShardRechargeCo());
        }

        private IEnumerator ShardRechargeCo()
        {
            isRecharging = true;
            while (currentCharges < maxCharges)
            {
                yield return new WaitForSeconds(cooldown);
                currentCharges++;
            }
            isRecharging = false;
        }

        // ---- 移动碎片：放出后飞向最近敌人 ----
        private void HandleShardMoving()
        {
            CreateShard();
            currentShard.MoveTowardsClosestTarget(shardSpeed);
            SetSkillOnCooldown();
        }

        // ---- 常规：原地放置，计时/碰敌爆炸 ----
        private void HandleShardRegular()
        {
            CreateShard();
            SetSkillOnCooldown();
        }

        public void CreateShard()
        {
            if (shardPrefab == null) return;

            GameObject shard = Instantiate(shardPrefab, transform.position, Quaternion.identity);
            currentShard = shard.GetComponent<SkillObject_Shard>();
            currentShard.SetupShard(this);

            // 传送类升级：碎片存活更久，且其爆炸时强制进入冷却
            if (Unlocked(SkillUpgradeType.Shard_Teleport) || Unlocked(SkillUpgradeType.Shard_TeleportHpRewind))
                currentShard.OnExplode += ForceCooldown;
        }

        // 供 Skill_Dash 在冲刺时生成裸碎片（不与 currentShard 绑定、独立计时爆炸）
        public void CreateRawShard()
        {
            if (shardPrefab == null) return;

            bool canMove = Unlocked(SkillUpgradeType.Shard_MoveToEnemy) || Unlocked(SkillUpgradeType.Shard_Multicast);
            GameObject shard = Instantiate(shardPrefab, transform.position, Quaternion.identity);
            shard.GetComponent<SkillObject_Shard>().SetupShard(this, detonateTime, canMove, shardSpeed);
        }

        // 供领域 ShardSpam 在指定目标处生成裸碎片（独立计时爆炸，可令其飞向最近敌人）
        public void CreateRawShard(Vector3 position, bool moveToClosestTarget = false)
        {
            if (shardPrefab == null) return;

            GameObject shard = Instantiate(shardPrefab, position, Quaternion.identity);
            shard.GetComponent<SkillObject_Shard>().SetupShard(this, detonateTime, moveToClosestTarget, shardSpeed);
        }

        public float GetDetonateTime()
        {
            if (Unlocked(SkillUpgradeType.Shard_Teleport) || Unlocked(SkillUpgradeType.Shard_TeleportHpRewind))
                return shardExistDuration;
            return detonateTime;
        }

        private void ForceCooldown()
        {
            if (!OnCooldown())
            {
                SetSkillOnCooldown();
                if (currentShard != null) currentShard.OnExplode -= ForceCooldown;
            }
        }
    }
}
