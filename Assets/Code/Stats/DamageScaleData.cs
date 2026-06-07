using System;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 单次攻击/技能的伤害与异常状态【缩放参数】。每个技能升级档（UpgradeData）/普攻各持一份，
    /// 在命中时与 <see cref="Entity_Stats"/> 的属性相乘得出本次 <see cref="AttackData"/>。
    /// 把原先散落在 Entity_Combat/Entity_StatusHandler 上的硬编码缩放/时长收进数据包（§11.8）。
    /// 字段在 §11.8（P3）正式启用：P1 仅作为 UpgradeData 的成员存在。对齐教程 DamageScaleData。
    /// </summary>
    [Serializable]
    public class DamageScaleData
    {
        [Header("Damage")]
        public float physical = 1f;     // 物理伤害倍率
        public float elemental = 1f;    // 元素伤害倍率

        [Header("Chill（冰冻）")]
        public float chillDuration = 3f;
        public float chillSlowMultiplier = .2f;

        [Header("Burn（灼烧）")]
        public float burnDuration = 3f;
        public float burnDamageScale = 1f;   // 灼烧总伤 = 火属性 × 此系数

        [Header("Shock（感电）")]
        public float shockDuration = 3f;
        public float shockDamageScale = 1f;  // 链击伤害 = 雷属性 × 此系数
        public float shockCharge = .4f;      // 每次命中累积的蓄能
    }
}
