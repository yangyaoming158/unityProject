using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 仓库面板：三栏——左玩家背包、中仓库物品、右材料堆。由 <c>Object_Blacksmith.Interact</c> 经 <see cref="UI_Root"/>
    /// 打开（注入对应 <see cref="Inventory_Storage"/>），订阅玩家背包与仓库的变更实时刷新三栏。对齐教程 UI_Storage。
    /// </summary>
    public class UI_Storage : MonoBehaviour
    {
        private Inventory_Storage storage;
        private Inventory_Player inventory;

        [SerializeField] private UI_ItemSlotParent playerInventoryParent; // 左：玩家背包
        [SerializeField] private UI_ItemSlotParent storageItemParent;     // 中：仓库（非材料）
        [SerializeField] private UI_ItemSlotParent materialStashParent;   // 右：材料堆

        public void SetupStorageUI(Inventory_Storage storage)
        {
            this.storage = storage;
            inventory = storage != null ? storage.playerInventory : null;

            // 先退订再订阅，避免反复打开叠加多次回调
            if (storage != null)
            {
                storage.OnInventoryChange -= UpdateUI;
                storage.OnInventoryChange += UpdateUI;
            }
            if (inventory != null)
            {
                inventory.OnInventoryChange -= UpdateUI;
                inventory.OnInventoryChange += UpdateUI;
            }

            foreach (var slot in GetComponentsInChildren<UI_StorageSlot>(true))
                slot.SetStorage(storage);

            UpdateUI();
        }

        private void OnDisable()
        {
            if (storage != null) storage.OnInventoryChange -= UpdateUI;
            if (inventory != null) inventory.OnInventoryChange -= UpdateUI;
        }

        private void UpdateUI()
        {
            if (storage == null) return;
            if (inventory != null && playerInventoryParent != null)
                playerInventoryParent.UpdateSlots(inventory.itemList);
            if (storageItemParent != null) storageItemParent.UpdateSlots(storage.itemList);
            if (materialStashParent != null) materialStashParent.UpdateSlots(storage.materialStash);
        }
    }
}
