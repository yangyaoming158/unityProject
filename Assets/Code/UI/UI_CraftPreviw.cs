using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 合成配方预览：显示选中产物的图标/名称/属性 + 所需材料（已有/需要）+ 合成按钮（材料不足时禁用）。
    /// 合成走 <c>Inventory_Storage.CraftItem</c>（按 背包→仓库→材料堆 扣料）。对齐教程 UI_CraftPreviw（沿用其拼写）。
    /// </summary>
    public class UI_CraftPreviw : MonoBehaviour
    {
        private Inventory_Storage storage;
        private ItemDataSO currentItem;

        [SerializeField] private Image outputIcon;
        [SerializeField] private TextMeshProUGUI outputName;
        [SerializeField] private TextMeshProUGUI outputInfo;
        [SerializeField] private Button craftButton;
        private UI_CraftPreviwSlot[] recipeSlots;

        private void Awake()
        {
            recipeSlots = GetComponentsInChildren<UI_CraftPreviwSlot>(true);
            if (craftButton != null) craftButton.onClick.AddListener(TryCraft); // Awake 只跑一次，不会重复挂
        }

        public void ShowRecipe(ItemDataSO itemData, Inventory_Storage storage)
        {
            this.storage = storage;
            currentItem = itemData;

            if (outputIcon != null)
            {
                outputIcon.sprite = itemData != null ? itemData.itemIcon : null;
                outputIcon.color = itemData != null ? Color.white : Color.clear;
            }
            if (outputName != null) outputName.text = itemData != null ? itemData.itemName : "";
            if (outputInfo != null) outputInfo.text = BuildInfo(itemData);

            Refresh(storage);
        }

        public void Refresh(Inventory_Storage storage)
        {
            this.storage = storage;
            if (recipeSlots == null) recipeSlots = GetComponentsInChildren<UI_CraftPreviwSlot>(true);
            if (currentItem == null || storage == null) return;

            var recipe = currentItem.craftRecipe;
            for (int i = 0; i < recipeSlots.Length; i++)
            {
                if (recipe != null && i < recipe.Length && recipe[i] != null && recipe[i].itemData != null)
                {
                    int need = recipe[i].stackSize;
                    int have = storage.GetAvailableAmountOf(recipe[i].itemData);
                    recipeSlots[i].SetSlot(recipe[i].itemData, have, need);
                }
                else recipeSlots[i].Hide();
            }

            if (craftButton != null) craftButton.interactable = storage.CanCraftItem(currentItem);
        }

        public void TryCraft()
        {
            if (storage == null || currentItem == null) return;
            storage.CraftItem(currentItem); // 成功后 OnInventoryChange → UI_Craft.RefreshPreview → 本 Refresh
        }

        // 装备：逐条列修饰器（材料/消耗品配方少见，留空）。复用 UI_StatSlot 的属性名。
        private string BuildInfo(ItemDataSO itemData)
        {
            var equipment = itemData as EquipmentDataSO;
            if (equipment == null || equipment.modifiers == null) return "";

            StringBuilder sb = new StringBuilder();
            foreach (var mod in equipment.modifiers)
                sb.AppendLine("+ " + mod.value + " " + UI_StatSlot.GetStatDisplayName(mod.statType));
            return sb.ToString();
        }
    }
}
