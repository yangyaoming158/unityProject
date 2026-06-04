namespace Game.Core
{
    /// <summary>
    /// 单条属性修饰器：在某个 Stat 的 baseValue 之上叠加 value。
    /// source 标识来源（某件装备 / 某个 buff），便于卸下装备或 buff 结束时
    /// 按来源精确移除它添加过的全部修饰器（见 Stat.RemoveModifier）。
    /// 运行时数据，不参与序列化。对齐教程 StatModifier。
    /// </summary>
    public class StatModifier
    {
        public float value;
        public object source;

        public StatModifier(float value, object source)
        {
            this.value = value;
            this.source = source;
        }
    }
}
