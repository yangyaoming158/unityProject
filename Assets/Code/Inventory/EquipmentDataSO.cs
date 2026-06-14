using System;
using UnityEngine;
using Game.Core; // StatType

namespace Game.Inventory
{
    /// <summary>
    /// 装备数据：在 <see cref="ItemDataSO"/> 基础上带一组属性修饰器。装备时按物品实例 id 作来源把这些修饰器
    /// 加到玩家 <see cref="Entity_Stats"/>，卸下按同来源移除（复用 §09 的 Stat 按来源叠加/还原机制）。
    /// 对齐教程 EquipmentDataSO。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Equipment item", fileName = "Equipment data - ")]
    public class EquipmentDataSO : ItemDataSO
    {
        [Header("Item modifiers")]
        public ItemModifier[] modifiers;
    }

    /// <summary>
    /// 单条装备修饰：属性类型 + 数值。装备时 entityStats.GetStatByType(statType).AddModifier(value, 来源)。
    /// </summary>
    [Serializable]
    public class ItemModifier
    {
        public StatType statType;
        public float value;
    }
}
