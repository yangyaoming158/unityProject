using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 时间残影技能：召唤一个玩家分身（<see cref="SkillObject_TimeEcho"/>）协助作战。升级档决定残影
    /// 能否攻击 / 攻击次数 / 命中概率复制，以及死亡后是否化为精灵飞回玩家治疗·净化·减 CD。
    /// 由 E 键经 <see cref="Game.Player.Player"/> → <see cref="TryUseSkill"/> 触发；冲刺也可经
    /// <see cref="Skill_Dash"/> 直接 <see cref="CreateTimeEcho"/> 生成。对齐教程 Skill_TimeEcho。
    /// </summary>
    public class Skill_TimeEcho : Skill_Base
    {
        [SerializeField] private GameObject timeEchoPrefab;
        [SerializeField] private float timeEchoDuration = 3f;

        [Header("Attack Upgrades")]
        [SerializeField] private int maxAttacks = 3;
        [SerializeField] private float duplicateChance = .3f;

        [Header("Heal / Wisp Upgrades")]
        [Tooltip("精灵飞回玩家时，按残影承受过的伤害 × 此比例回血")]
        [SerializeField] private float damagePercentHealed = .3f;
        [Tooltip("减 CD 精灵触玩家时，所有技能冷却减少的秒数")]
        [SerializeField] private float cooldownReducedInSeconds = 1f;

        public override void TryUseSkill()
        {
            if (CanUseSkill() == false) return;

            CreateTimeEcho();
            SetSkillOnCooldown(); // 手动施放才进冷却；冲刺/领域生成的残影走 CreateTimeEcho 不受此 gate
        }

        /// 在指定位置（默认玩家处）生成一个残影。冲刺 clone 与领域刷屏也调用此入口。
        public void CreateTimeEcho(Vector3? targetPosition = null)
        {
            if (timeEchoPrefab == null) return;

            Vector3 position = targetPosition ?? transform.position;
            GameObject timeEcho = Instantiate(timeEchoPrefab, position, Quaternion.identity);
            timeEcho.GetComponent<SkillObject_TimeEcho>()?.SetupEcho(this);
        }

        // ---------------- 升级档分发（残影/精灵据此取值） ----------------

        public float GetEchoDuration() => timeEchoDuration;

        /// 残影可发动的攻击次数：单击/可复制档 1 次，多重攻击档 maxAttacks，其余 0（不攻击）。
        public int GetMaxAttacks()
        {
            if (upgradeType == SkillUpgradeType.TimeEcho_SingleAttack || upgradeType == SkillUpgradeType.TimeEcho_ChanceToDuplicate)
                return 1;
            if (upgradeType == SkillUpgradeType.TimeEcho_MultiAttack)
                return maxAttacks;
            return 0;
        }

        /// 残影命中后再生成一个残影的概率（仅 ChanceToDuplicate 档 > 0）。
        public float GetDuplicateChance()
            => upgradeType == SkillUpgradeType.TimeEcho_ChanceToDuplicate ? duplicateChance : 0f;

        /// 死亡后是否化为精灵飞回玩家（治疗/净化/减 CD 三档均会）。
        public bool ShouldBeWisp()
            => upgradeType == SkillUpgradeType.TimeEcho_HealWisp
            || upgradeType == SkillUpgradeType.TimeEcho_CleanseWisp
            || upgradeType == SkillUpgradeType.TimeEcho_CooldownWisp;

        public float GetPercentOfDamageHealed() => ShouldBeWisp() ? damagePercentHealed : 0f;

        public float GetCooldownReduceInSeconds()
            => upgradeType == SkillUpgradeType.TimeEcho_CooldownWisp ? cooldownReducedInSeconds : 0f;

        public bool CanRemoveNegativeEffects()
            => upgradeType == SkillUpgradeType.TimeEcho_CleanseWisp;
    }
}
