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
        [Header("Merchant details")]
        [Range(0, 10000)] public int itemPrice = 100;        // 商店买入价；卖出价 = ×0.35（见 Inventory_Item）
        public int minStackSizeAtShop = 1;                   // 商人进货时该物品的随机堆叠下/上限
        public int maxStackSizeAtShop = 1;

        [Header("Drop details")]
        [Range(0, 1000)] public int itemRarity = 100;        // 稀有度：越高越罕见，并占更多掉落预算
        [Range(0, 100)] public float dropChance;             // 由 itemRarity 反推（OnValidate 自动填，只读展示）
        [Range(0, 100)] public float maxDropChance = 65f;    // 掉落概率封顶

        [Header("Craft details")]
        public Inventory_Item[] craftRecipe;                 // 合成配方：所需材料 + 各自数量（只用 itemData/stackSize）

        [Header("Item details")]
        public string itemName;
        public Sprite itemIcon;
        public ItemType itemType;
        public int maxStackSize = 1;

        [Header("Item effect")]
        public ItemEffect_DataSO itemEffect;

        private void OnValidate() => dropChance = GetDropChance();

        /// 由稀有度反推掉落概率：稀有度越高越罕见，结果封顶 maxDropChance。掉落系统（§14-C5）按此掷骰。
        public float GetDropChance()
        {
            float maxRarity = 1000f;
            float chance = (maxRarity - itemRarity + 1) / maxRarity * 100f;
            return Mathf.Min(chance, maxDropChance);
        }
    }
}
