using System;

namespace Game.Inventory
{
    /// <summary>
    /// 一个装备槽：限定 <see cref="slotType"/>（按物品 <see cref="ItemType"/> 匹配）+ 当前装备的物品。
    /// 玩家背包 <see cref="Inventory_Player"/> 持一组槽（武器/护甲/饰品）。对齐教程 Inventory_EquipmentSlot。
    /// </summary>
    [Serializable]
    public class Inventory_EquipmentSlot
    {
        public ItemType slotType;
        public Inventory_Item equipedItem;

        public Inventory_Item GetEquipedItem() => equipedItem;
        public bool HasItem() => equipedItem != null && equipedItem.itemData != null;
    }
}
