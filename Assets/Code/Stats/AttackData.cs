namespace Game.Core
{
    /// <summary>
    /// 单次攻击/技能命中的【伤害数据包】：物理/元素伤害 + 暴击 + 主元素 + 异常状态参数。
    /// 由攻击方 <see cref="Entity_Stats"/> 的属性 × 本次 <see cref="DamageScaleData"/> 一次性算出，
    /// 命中时交给目标 <see cref="IDamagable.TakeDamage"/> 与 <see cref="Entity_StatusHandler"/>。
    /// 普攻/技能/投射物共用此路径（§11.8）。对齐教程 AttackData。
    /// </summary>
    public class AttackData
    {
        public float physicalDamage;
        public float elementalDamage;
        public bool isCrit;
        public ElementType element;
        public ElementalEffectData effectData;

        public AttackData(Entity_Stats stats, DamageScaleData scale)
        {
            if (scale == null) scale = new DamageScaleData();

            physicalDamage = stats != null ? stats.GetPhysicalDamage(out isCrit, scale.physical) : 0f;
            elementalDamage = stats != null ? stats.GetElementalDamage(out element, scale.elemental) : 0f;
            effectData = new ElementalEffectData(stats, scale);
        }
    }
}
