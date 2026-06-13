using UnityEngine;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 所有玩家技能的基类：持当前升级档 + 冷却 + 伤害缩放，提供"能否使用/冷却"通用逻辑。
    /// 具体技能（<see cref="Skill_Dash"/>/<see cref="Skill_Shard"/>）继承并实现 <see cref="TryUseSkill"/>。
    /// 挂在 Player_SkillManager 下的技能子物体上。对齐教程 Skill_Base，套用本项目命名空间。
    /// </summary>
    public class Skill_Base : MonoBehaviour
    {
        // Player 类型在 Game.Player 命名空间，从 Game.Skills 引用须全限定（否则解析为命名空间，见 CLAUDE.md）
        public Game.Player.Player_SkillManager skillManager { get; private set; }
        public Game.Player.Player player { get; private set; }
        public DamageScaleData damageScaleData { get; private set; }

        [Header("General details")]
        [SerializeField] protected SkillType skillType;
        [SerializeField] protected SkillUpgradeType upgradeType;
        [SerializeField] protected float cooldown;
        private float lastTimeUsed;

        protected virtual void Awake()
        {
            skillManager = GetComponentInParent<Game.Player.Player_SkillManager>();
            player = GetComponentInParent<Game.Player.Player>();
            lastTimeUsed = lastTimeUsed - cooldown; // 让游戏开局即可用（不在冷却中）
        }

        /// 由输入/状态触发尝试使用技能；具体技能重写。基类空实现。
        public virtual void TryUseSkill() { }

        /// 技能树节点解锁时调用：切换升级档 + 冷却 + 伤害缩放。
        public void SetSkillUpgrade(UpgradeData upgrade)
        {
            if (upgrade == null) return;
            upgradeType = upgrade.upgradeType;
            cooldown = upgrade.cooldown;
            damageScaleData = upgrade.damageScaleData;
            ResetCooldown(); // 解锁/换档后把冷却基线对齐新 cooldown → 解锁即可用（否则会卡一个旧基线的冷却）
        }

        /// 技能树节点退还时调用：打回未解锁（效果失效）。
        public void ResetSkillUpgrade()
        {
            upgradeType = SkillUpgradeType.None;
        }

        public virtual bool CanUseSkill()
        {
            if (upgradeType == SkillUpgradeType.None)
                return false;

            if (OnCooldown())
            {
                Debug.Log($"{skillType} 冷却中");
                return false;
            }

            return true;
        }

        protected bool Unlocked(SkillUpgradeType upgradeToCheck) => upgradeType == upgradeToCheck;

        protected bool OnCooldown() => Time.time < lastTimeUsed + cooldown;
        public void SetSkillOnCooldown() => lastTimeUsed = Time.time;
        // 减少剩余冷却 seconds 秒（让技能提前可用）。就绪时刻 = lastTimeUsed + cooldown，
        // 故须 -= 把 lastTimeUsed 往前挪（教程此处写成 += 实为反向 bug，本项目修正为 -=）。
        public void ReduceCooldownBy(float seconds) => lastTimeUsed -= seconds;
        // 解锁/换档即可用：把 lastTimeUsed 回拨整个 cooldown，使 OnCooldown 立即为 false（对齐教程 ResetCooldown）。
        public void ResetCooldown() => lastTimeUsed = Time.time - cooldown;
    }
}
