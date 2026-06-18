using System.Text;
using TMPro;
using UnityEngine;
using Game.Core;       // StatType
using Game.Inventory;  // Inventory_Item, ItemType

namespace Game.UI
{
    /// <summary>
    /// 物品悬浮提示：显示名称 / 类型 / 详情（材料=用途、消耗品=效果描述、装备=修饰器列表 + 可选唯一效果）。
    /// 对齐教程 UI_ItemToolTip，适配本项目 StatType（无 ElementalDamage/ArmorReduction）。依赖 TextMeshPro。
    /// </summary>
    public class UI_ItemToolTip : UI_ToolTip
    {
        [SerializeField] private TextMeshProUGUI itemName;
        [SerializeField] private TextMeshProUGUI itemType;
        [SerializeField] private TextMeshProUGUI itemInfo;

        public void ShowToolTip(bool show, RectTransform targetRect, Inventory_Item itemToShow)
        {
            base.ShowToolTip(show, targetRect);
            if (!show || itemToShow == null || itemToShow.itemData == null) return;

            if (itemName != null) itemName.text = itemToShow.itemData.itemName;
            if (itemType != null) itemType.text = itemToShow.itemData.itemType.ToString();
            if (itemInfo != null) itemInfo.text = GetItemInfo(itemToShow);
        }

        /// 商店用：在基础详情后追加买价/卖价（§14-C4）。
        public void ShowToolTip(bool show, RectTransform targetRect, Inventory_Item itemToShow, bool showBuyPrice, bool showSellPrice)
        {
            ShowToolTip(show, targetRect, itemToShow);
            if (!show || itemToShow == null || itemInfo == null) return;

            if (showBuyPrice)
                itemInfo.text += "\n<color=#FFD24A>Buy: " + itemToShow.buyPrice + " gold</color>";
            else if (showSellPrice)
                itemInfo.text += "\n<color=#FFD24A>Sell: " + Mathf.RoundToInt(itemToShow.sellPrice) + " gold</color>";
        }

        private string GetItemInfo(Inventory_Item item)
        {
            if (item.itemData.itemType == ItemType.Material)
                return "Used for crafting.";

            if (item.itemData.itemType == ItemType.Consumable)
                return item.itemEffect != null ? item.itemEffect.effectDescription : "";

            // 装备：逐条列修饰器
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("");
            if (item.modifiers != null)
            {
                foreach (var mod in item.modifiers)
                {
                    string modType = GetStatNameByType(mod.statType);
                    string modValue = IsPercentageStat(mod.statType) ? mod.value + "%" : mod.value.ToString();
                    sb.AppendLine("+ " + modValue + " " + modType);
                }
            }

            if (item.itemEffect != null)
            {
                sb.AppendLine("");
                sb.AppendLine("Unique effect:");
                sb.AppendLine(item.itemEffect.effectDescription);
            }

            return sb.ToString();
        }

        private string GetStatNameByType(StatType type) => UI_StatSlot.GetStatDisplayName(type);

        private bool IsPercentageStat(StatType type) => UI_StatSlot.IsPercentageStatType(type);
    }
}
