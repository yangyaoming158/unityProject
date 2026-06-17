using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 可合成物品列表里的一行：显示产物图标 + 名称，点击 → 通知 <see cref="UI_Craft"/> 选中它、刷新右侧配方预览。
    /// itemData 由 UI_Craft 在打开时从 craftableItems 列表注入（运行时赋值，无需序列化）。对齐教程 UI_CraftListButton。
    /// </summary>
    public class UI_CraftListButton : MonoBehaviour, IPointerDownHandler
    {
        public ItemDataSO itemData { get; private set; }
        private UI_Craft craftUI;

        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;

        public void SetCraftUI(UI_Craft craftUI) => this.craftUI = craftUI;

        public void Setup(ItemDataSO data)
        {
            itemData = data;
            if (icon != null)
            {
                icon.sprite = data != null ? data.itemIcon : null;
                icon.color = data != null ? Color.white : Color.clear;
            }
            if (nameText != null) nameText.text = data != null ? data.itemName : "";
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (craftUI != null && itemData != null) craftUI.SelectItem(itemData);
        }
    }
}
