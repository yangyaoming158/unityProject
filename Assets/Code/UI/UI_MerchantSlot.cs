using UnityEngine;
using UnityEngine.EventSystems;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 商店面板里的格子：货架格点击=买、玩家背包格点击=卖（按住 Ctrl=整叠），走金币。复用基类图标/堆叠显示，
    /// 悬浮提示改用带价格的重载（货架显示买价、背包显示卖价）。<see cref="slotType"/> 决定买/卖方向。对齐教程 UI_MerchantSlot。
    /// </summary>
    public class UI_MerchantSlot : UI_ItemSlot
    {
        private enum MerchantSlotType { MerchantStock, PlayerInventory }
        [Space]
        [SerializeField] private MerchantSlotType slotType = MerchantSlotType.MerchantStock;

        private Inventory_Merchant merchant;
        public void SetMerchant(Inventory_Merchant merchant) => this.merchant = merchant;

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (itemInSlot == null || merchant == null || inventory == null) return;

            bool fullStack = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (slotType == MerchantSlotType.MerchantStock)
                merchant.TryBuyItem(itemInSlot, inventory, fullStack);
            else
                merchant.TrySellItem(itemInSlot, inventory, fullStack);

            RefreshToolTipAfterAction();
        }

        // hover 时带价格：货架显示买价、背包显示卖价
        public override void OnPointerEnter(PointerEventData eventData)
        {
            if (itemInSlot == null || ui == null || ui.itemToolTip == null) return;
            bool isStock = slotType == MerchantSlotType.MerchantStock;
            ui.itemToolTip.ShowToolTip(true, rect, itemInSlot, isStock, !isStock);
        }
    }
}
