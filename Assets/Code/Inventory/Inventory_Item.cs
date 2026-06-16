using System;
using Game.Core; // Entity_Stats, Stat

namespace Game.Inventory
{
    /// <summary>
    /// 背包中的一件物品（运行时实例，非 SO）：指向静态 <see cref="ItemDataSO"/> + 当前堆叠数；若为装备则带一份
    /// 修饰器数组。装备时按唯一 <see cref="itemId"/> 作来源把修饰器加到 <see cref="Entity_Stats"/>，卸下按同
    /// 来源移除（这样多件同名装备各自独立叠加/还原）。对齐教程 Inventory_Item，适配本项目 Stat 按来源机制。
    /// </summary>
    [Serializable]
    public class Inventory_Item
    {
        private string itemId;   // 唯一来源标识（itemName + GUID），作 StatModifier 的 source

        public ItemDataSO itemData;
        public int stackSize = 1;

        public ItemModifier[] modifiers { get; private set; }
        public ItemEffect_DataSO itemEffect;

        public int buyPrice { get; private set; }    // 从商人买入的价格（= itemData.itemPrice）
        public float sellPrice { get; private set; } // 卖给商人的价格（= itemPrice × 0.35）

        public Inventory_Item(ItemDataSO itemData)
        {
            this.itemData = itemData;
            itemEffect = itemData.itemEffect;
            buyPrice = itemData.itemPrice;
            sellPrice = itemData.itemPrice * .35f;
            modifiers = AsEquipment()?.modifiers;
            itemId = itemData.itemName + " - " + Guid.NewGuid();
        }

        /// 装备：把本物品的修饰器加到玩家属性（来源 = itemId）。
        public void AddModifiers(Entity_Stats stats)
        {
            if (modifiers == null || stats == null) return;
            foreach (var mod in modifiers)
            {
                Stat stat = stats.GetStatByType(mod.statType);
                if (stat != null) stat.AddModifier(mod.value, itemId);
            }
        }

        /// 卸下：按 itemId 移除本物品加过的全部修饰器。
        public void RemoveModifiers(Entity_Stats stats)
        {
            if (modifiers == null || stats == null) return;
            foreach (var mod in modifiers)
            {
                Stat stat = stats.GetStatByType(mod.statType);
                if (stat != null) stat.RemoveModifier(itemId);
            }
        }

        public void AddItemEffect(Game.Player.Player player) => itemEffect?.Subscribe(player);
        public void RemoveItemEffect() => itemEffect?.Unsubscribe();

        private EquipmentDataSO AsEquipment() => itemData as EquipmentDataSO;

        public bool CanAddStack() => stackSize < itemData.maxStackSize;
        public void AddStack() => stackSize++;
        public void RemoveStack() => stackSize--;
    }
}
