using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 背包面板：把玩家背包 itemList 映射到一组预置的 UI_ItemSlot 上，订阅 OnInventoryChange 实时刷新。
    /// 装备槽在 §13-C3 接入。对齐教程 UI_Inventory，宿主为 UI_Root（I 键开关）。
    /// </summary>
    public class UI_Inventory : MonoBehaviour
    {
        private Inventory_Player inventory;
        private UI_ItemSlot[] uiItemSlots;

        [SerializeField] private Transform uiItemSlotParent;
        [SerializeField] private UI_EquipSlotParent uiEquipSlotParent; // §13-C3 装备槽容器
        [SerializeField] private Transform uiStatSlotParent;           // §13-C4 角色属性面板

        private UI_StatSlot[] uiStatSlots;

        private void Awake()
        {
            if (uiItemSlotParent != null)
                uiItemSlots = uiItemSlotParent.GetComponentsInChildren<UI_ItemSlot>(true);
            if (uiStatSlotParent != null)
                uiStatSlots = uiStatSlotParent.GetComponentsInChildren<UI_StatSlot>(true);

            inventory = FindFirstObjectByType<Inventory_Player>();
            if (inventory != null)
            {
                inventory.OnInventoryChange += UpdateUI;
                UpdateUI();
            }
        }

        private void OnDestroy()
        {
            if (inventory != null) inventory.OnInventoryChange -= UpdateUI;
        }

        private void UpdateUI()
        {
            UpdateInventorySlots();
            if (uiEquipSlotParent != null)
                uiEquipSlotParent.UpdateEquipmentSlots(inventory.equipList);
            UpdateStatSlots();
        }

        /// 刷新角色属性面板每一行（装备/卸下改属性后调用）。
        private void UpdateStatSlots()
        {
            if (uiStatSlots == null) return;
            foreach (var slot in uiStatSlots)
                slot.UpdateStatValue();
        }

        /// 按顺序把 itemList 填进格子；多出来的格子清空。
        private void UpdateInventorySlots()
        {
            if (uiItemSlots == null) return;
            var itemsList = inventory.itemList;

            for (int i = 0; i < uiItemSlots.Length; i++)
                uiItemSlots[i].UpdateSlot(i < itemsList.Count ? itemsList[i] : null);
        }
    }
}
