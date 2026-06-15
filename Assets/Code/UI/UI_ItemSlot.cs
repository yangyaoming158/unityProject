using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 背包格子：显示一件物品的图标 + 堆叠数（>1 才显示数字）。点击：消耗品→使用，装备→穿戴，材料→无操作。
    /// 悬浮提示在 §13-C4 接入（ui.itemToolTip）。对齐教程 UI_ItemSlot，适配本项目 UI_Root / Inventory_Player。
    /// </summary>
    public class UI_ItemSlot : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Inventory_Item itemInSlot { get; private set; }
        protected Inventory_Player inventory;
        protected UI_Root ui;
        protected RectTransform rect;

        [Header("UI Slot Setup")]
        [SerializeField] private Image itemIcon;
        [SerializeField] private TextMeshProUGUI itemStackSize;

        protected virtual void Awake()
        {
            ui = GetComponentInParent<UI_Root>();
            rect = GetComponent<RectTransform>();
            inventory = FindAnyObjectByType<Inventory_Player>();
        }

        public virtual void OnPointerDown(PointerEventData eventData)
        {
            if (itemInSlot == null || inventory == null) return;
            if (itemInSlot.itemData.itemType == ItemType.Material) return; // 材料不可点用

            if (itemInSlot.itemData.itemType == ItemType.Consumable)
            {
                // 消耗品效果在 §13-C5 接入；当前未配效果（itemEffect==null）则不可用
                if (itemInSlot.itemEffect == null || itemInSlot.itemEffect.CanBeUsed() == false) return;
                inventory.TryUseItem(itemInSlot);
            }
            else
            {
                inventory.TryEquipItem(itemInSlot); // 武器/护甲/饰品 → 穿戴
            }

            RefreshToolTipAfterAction();
        }

        /// 点击操作（使用/穿戴/卸下）后刷新提示：本格可能已变空或换了物品，避免提示停留在旧物品上。
        protected void RefreshToolTipAfterAction()
        {
            if (ui == null || ui.itemToolTip == null) return;
            if (itemInSlot != null) ui.itemToolTip.ShowToolTip(true, rect, itemInSlot);
            else ui.itemToolTip.ShowToolTip(false, null);
        }

        /// 用一件物品（或 null = 清空）刷新本格子的图标与堆叠数字。
        public void UpdateSlot(Inventory_Item item)
        {
            itemInSlot = item;

            if (itemInSlot == null)
            {
                if (itemStackSize != null) itemStackSize.text = "";
                if (itemIcon != null) itemIcon.color = Color.clear; // 空格子：图标透明
                return;
            }

            Color color = Color.white; color.a = .9f;
            if (itemIcon != null)
            {
                itemIcon.color = color;
                itemIcon.sprite = itemInSlot.itemData.itemIcon;
            }
            if (itemStackSize != null)
                itemStackSize.text = item.stackSize > 1 ? item.stackSize.ToString() : "";
        }

        public virtual void OnPointerEnter(PointerEventData eventData)
        {
            if (itemInSlot == null || ui == null || ui.itemToolTip == null) return;
            ui.itemToolTip.ShowToolTip(true, rect, itemInSlot);
        }

        public virtual void OnPointerExit(PointerEventData eventData)
        {
            if (ui != null && ui.itemToolTip != null) ui.itemToolTip.ShowToolTip(false, null);
        }
    }
}
