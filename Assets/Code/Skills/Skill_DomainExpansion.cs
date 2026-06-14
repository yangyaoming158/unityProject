using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 领域展开（§12 终极技，F 键释放）：在玩家处生成一个会扩张的领域圈。三档升级——
    /// <b>SlowingDown</b>（瞬发，玩家自由活动，域内敌人大幅减速）/ <b>EchoSpam</b>（升空刷残影）/
    /// <b>ShardSpam</b>（升空刷碎片）。升空两档经 <see cref="Game.Player.Player_DomainState"/> 每帧驱动
    /// <see cref="DoSpellCasting"/>；减速由 <see cref="SkillObject_DomainExpansion"/> 进出触发器施加。
    /// 对齐教程 Skill_DomainExpansion，套本项目架构（减速走 Entity.SlowDownEntity(…, hold)）。
    /// </summary>
    public class Skill_DomainExpansion : Skill_Base
    {
        [SerializeField] private GameObject domainPrefab;

        [Header("Slowing Down 档")]
        [SerializeField] private float slowDownPercent = .8f;
        [SerializeField] private float slowDownDomainDuration = 5f;

        [Header("Shard Spam 档")]
        [SerializeField] private int shardsToCast = 10;
        [SerializeField] private float shardCastDomainSlow = .8f; // 80%：域内敌人重度减速但仍可动（原 1f=完全定身）
        [SerializeField] private float shardCastDomainDuration = 8f;

        [Header("Echo Spam 档")]
        [SerializeField] private int echoToCast = 8;
        [SerializeField] private float echoCastDomainSlow = .8f;  // 80%：域内敌人重度减速但仍可动（原 1f=完全定身）
        [SerializeField] private float echoCastDomainDuration = 6f;

        [Header("Domain 通用")]
        public float maxDomainSize = 10f;
        public float expandSpeed = 3f;

        private float spellCastTimer;
        private float spellsPerSecond;
        // 被困在领域内的敌人（持续减速 + 刷屏施法的随机目标池）。Enemy 在 Game.Enemy 命名空间，须全限定。
        private readonly List<Game.Enemy.Enemy> trappedTargets = new List<Game.Enemy.Enemy>();
        private Transform currentTarget;

        public override void TryUseSkill()
        {
            if (CanUseSkill() == false) return;

            // SlowingDown 是瞬发领域（不夺取控制）；EchoSpam/ShardSpam 进升空态由状态机驱动 DoSpellCasting。
            if (InstantDomain())
                CreateDomain();
            else
                player.EnterDomainState();

            SetSkillOnCooldown();
        }

        // 生成领域圈。position 省略时落在施法者(玩家)当前位置（瞬发减速档玩家在地面，没问题）；
        // 升空档须传玩家"升空前的地面位置"，否则领域会悬在半空、罩不到地面敌人 → 刷不出诱饵。
        public void CreateDomain(Vector3? position = null)
        {
            if (domainPrefab == null) return;

            spellsPerSecond = GetDomainDuration() > 0f ? GetSpellsToCast() / GetDomainDuration() : 0f;

            Vector3 pos = position ?? transform.position;
            GameObject domain = Instantiate(domainPrefab, pos, Quaternion.identity);
            domain.GetComponent<SkillObject_DomainExpansion>()?.SetupDomain(this);
        }

        // 升空态每帧调用：按 spellsPerSecond 周期对域内随机目标施放残影/碎片。
        public void DoSpellCasting()
        {
            if (spellsPerSecond <= 0f) return;

            spellCastTimer -= Time.deltaTime;

            if (currentTarget == null)
                currentTarget = FindTargetInDomain();

            if (currentTarget != null && spellCastTimer < 0f)
            {
                CastSpell(currentTarget);
                spellCastTimer = 1f / spellsPerSecond;
                currentTarget = null;
            }
        }

        private void CastSpell(Transform target)
        {
            if (upgradeType == SkillUpgradeType.Domain_EchoSpam)
            {
                Vector3 offset = Random.value < .5f ? new Vector3(1f, 0f) : new Vector3(-1f, 0f);
                skillManager?.timeEcho?.CreateTimeEcho(target.position + offset);
            }
            else if (upgradeType == SkillUpgradeType.Domain_ShardSpam)
            {
                skillManager?.shard?.CreateRawShard(target.position, true);
            }
        }

        private Transform FindTargetInDomain()
        {
            trappedTargets.RemoveAll(t => t == null || IsEnemyDead(t));
            if (trappedTargets.Count == 0) return null;
            return trappedTargets[Random.Range(0, trappedTargets.Count)].transform;
        }

        private static bool IsEnemyDead(Game.Enemy.Enemy enemy)
        {
            var h = enemy.GetComponent<Entity_Health>();
            return h != null && h.IsDead;
        }

        // ---------------- 升级档分发 ----------------

        public float GetDomainDuration()
        {
            if (upgradeType == SkillUpgradeType.Domain_SlowingDown) return slowDownDomainDuration;
            if (upgradeType == SkillUpgradeType.Domain_ShardSpam) return shardCastDomainDuration;
            if (upgradeType == SkillUpgradeType.Domain_EchoSpam) return echoCastDomainDuration;
            return 0f;
        }

        public float GetSlowPercentage()
        {
            if (upgradeType == SkillUpgradeType.Domain_SlowingDown) return slowDownPercent;
            if (upgradeType == SkillUpgradeType.Domain_ShardSpam) return shardCastDomainSlow;
            if (upgradeType == SkillUpgradeType.Domain_EchoSpam) return echoCastDomainSlow;
            return 0f;
        }

        private int GetSpellsToCast()
        {
            if (upgradeType == SkillUpgradeType.Domain_ShardSpam) return shardsToCast;
            if (upgradeType == SkillUpgradeType.Domain_EchoSpam) return echoToCast;
            return 0;
        }

        // SlowingDown 是瞬发领域（不升空、不夺取控制）；刷屏两档需升空悬停。
        public bool InstantDomain()
            => upgradeType != SkillUpgradeType.Domain_EchoSpam
            && upgradeType != SkillUpgradeType.Domain_ShardSpam;

        // ---------------- 领域目标管理（由 SkillObject_DomainExpansion 进出触发器调用）----------------

        public void AddTarget(Game.Enemy.Enemy enemy)
        {
            if (enemy != null && !trappedTargets.Contains(enemy)) trappedTargets.Add(enemy);
        }

        public void ClearTargets()
        {
            foreach (var enemy in trappedTargets)
                if (enemy != null) enemy.StopSlowDown(); // 解除持续减速（hold）
            trappedTargets.Clear();
            currentTarget = null;
        }
    }
}
