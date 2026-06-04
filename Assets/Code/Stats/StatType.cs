namespace Game.Core
{
    /// <summary>
    /// 战斗属性类型枚举。分组对应 Entity_Stats 里的字段分区
    /// （主属性 Major / 攻击 Offense / 元素 Elemental / 防御 Defense / 抗性 Resistance）。
    /// 用于按类型寻址裸 Stat（StatModifier、装备加成、buff 等场景）。
    /// 对齐教程 StatType，但命名贴合本项目（Game.Core）。
    /// </summary>
    public enum StatType
    {
        // --- 主属性 Major ---
        Strength,       // 力量：+物理伤害
        Agility,        // 敏捷：+闪避、+暴击率
        Intelligence,   // 智力：+元素伤害、+元素抗性
        Vitality,       // 体力：+最大生命

        // --- 攻击 Offense ---
        Damage,         // 基础物理伤害
        CritChance,     // 暴击率（%）
        CritPower,      // 暴击伤害倍率（%）
        AttackSpeed,    // 攻速倍率

        // --- 元素伤害 Elemental ---
        FireDamage,
        IceDamage,
        LightningDamage,

        // --- 防御 Defense ---
        MaxHealth,
        HealthRegen,    // 每秒生命回复
        Armor,          // 护甲（递减式减伤）
        Evasion,        // 闪避（%）

        // --- 抗性 Resistance ---
        FireResistance,
        IceResistance,
        LightningResistance,
    }

    /// <summary>
    /// 元素类型，用于元素伤害与其对应抗性 / 异常状态（冰冻 / 灼烧 / 感电）。
    /// </summary>
    public enum ElementType
    {
        None,
        Fire,
        Ice,
        Lightning,
    }
}
