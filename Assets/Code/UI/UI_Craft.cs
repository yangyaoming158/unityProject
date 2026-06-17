using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 合成面板（铁匠处，与仓库面板并排）：左侧可合成物品列表（<see cref="UI_CraftListButton"/>，从 craftableItems 注入），
    /// 右侧配方预览（<see cref="UI_CraftPreviw"/>）。订阅玩家背包 + 仓库变更，材料增减时实时刷新"已有/需要"与合成按钮可用性。
    /// 由 <c>Object_Blacksmith.Interact</c> 经 <see cref="UI_Root"/> 打开。对齐教程 UI_Craft。
    /// </summary>
    public class UI_Craft : MonoBehaviour
    {
        private Inventory_Storage storage;

        [SerializeField] private ItemListDataSO craftableItems; // 可合成产物清单（菜单填入若干 EquipmentDataSO）
        [SerializeField] private UI_CraftPreviw preview;
        private UI_CraftListButton[] listButtons;

        public void SetupCraftUI(Inventory_Storage storage)
        {
            this.storage = storage;

            if (storage != null)
            {
                storage.OnInventoryChange -= RefreshPreview;
                storage.OnInventoryChange += RefreshPreview;
                if (storage.playerInventory != null)
                {
                    storage.playerInventory.OnInventoryChange -= RefreshPreview;
                    storage.playerInventory.OnInventoryChange += RefreshPreview;
                }
            }

            if (listButtons == null) listButtons = GetComponentsInChildren<UI_CraftListButton>(true);

            ItemDataSO first = null;
            var items = craftableItems != null ? craftableItems.itemList : null;
            for (int i = 0; i < listButtons.Length; i++)
            {
                listButtons[i].SetCraftUI(this);
                if (items != null && i < items.Length && items[i] != null)
                {
                    listButtons[i].Setup(items[i]);
                    listButtons[i].gameObject.SetActive(true);
                    if (first == null) first = items[i];
                }
                else listButtons[i].gameObject.SetActive(false);
            }

            if (first != null) SelectItem(first);
        }

        public void SelectItem(ItemDataSO itemData)
        {
            if (preview != null) preview.ShowRecipe(itemData, storage);
        }

        private void RefreshPreview()
        {
            if (preview != null) preview.Refresh(storage);
        }

        private void OnDisable()
        {
            if (storage == null) return;
            storage.OnInventoryChange -= RefreshPreview;
            if (storage.playerInventory != null) storage.playerInventory.OnInventoryChange -= RefreshPreview;
        }
    }
}
