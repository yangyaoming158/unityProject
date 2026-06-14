namespace Game.Inventory
{
    /// <summary>
    /// 物品大类。装备槽按此匹配（武器/护甲/饰品各自的槽）。对齐教程 ItemType。
    /// </summary>
    public enum ItemType
    {
        Material,   // 材料（合成用，§14）
        Weapon,     // 武器
        Armor,      // 护甲
        Trinket,    // 饰品：戒指 / 护符 / 腰带
        Consumable, // 消耗品：药水 / 卷轴
    }
}
