using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 物品静态数据（ScriptableObject）：名称 / 图标 / 大类 / 最大堆叠 / 可选物品效果。
    /// 装备（<see cref="EquipmentDataSO"/>）与消耗品（<see cref="ConsumableItemDataSO"/>）继承它。
    /// 对齐教程 ItemDataSO。资产放 Assets/Data/Items/。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Material item", fileName = "Material data - ")]
    public class ItemDataSO : ScriptableObject
    {
        [Header("Item details")]
        public string itemName;
        public Sprite itemIcon;
        public ItemType itemType;
        public int maxStackSize = 1;

        [Header("Item effect")]
        public ItemEffect_DataSO itemEffect;
    }
}
