using System;
using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 一个技能树节点解锁后写给技能的一组配置：要切换到的升级档 + 冷却 + 伤害缩放。
    /// 由 <see cref="SkillDataSO.upgradeData"/> 持有，解锁时经 <see cref="Skill_Base.SetSkillUpgrade"/> 应用。
    /// 对齐教程 UpgradeData。
    /// </summary>
    [Serializable]
    public class UpgradeData
    {
        public SkillUpgradeType upgradeType;
        public float cooldown;
        public DamageScaleData damageScaleData = new DamageScaleData();
    }
}
