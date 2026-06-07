namespace Game.Core
{
    /// <summary>
    /// 单次攻击携带的【异常状态参数】：由攻击方 <see cref="Entity_Stats"/> 的元素属性 ×
    /// <see cref="DamageScaleData"/> 算出的冰冻/灼烧/感电时长与伤害。随 <see cref="AttackData"/> 一起
    /// 传给目标的 <see cref="Entity_StatusHandler.ApplyStatusEffect(ElementType, ElementalEffectData)"/>。
    /// 对齐教程 ElementalEffectData（本项目用扁平 fireDamage/lightningDamage，无 offense 分组）。
    /// </summary>
    public class ElementalEffectData
    {
        public float chillDuration;
        public float chillSlowMultiplier;

        public float burnDuration;
        public float totalBurnDamage;

        public float shockDuration;
        public float shockDamage;
        public float shockCharge;

        public ElementalEffectData(Entity_Stats stats, DamageScaleData scale)
        {
            chillDuration = scale.chillDuration;
            chillSlowMultiplier = scale.chillSlowMultiplier;

            burnDuration = scale.burnDuration;
            totalBurnDamage = (stats != null ? stats.fireDamage.GetValue() : 0f) * scale.burnDamageScale;

            shockDuration = scale.shockDuration;
            shockDamage = (stats != null ? stats.lightningDamage.GetValue() : 0f) * scale.shockDamageScale;
            shockCharge = scale.shockCharge;
        }
    }
}
