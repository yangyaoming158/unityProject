using TMPro;
using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 商店面板：左商人货架、右玩家背包，顶部金币数。订阅商人与玩家背包变更实时刷新。由 <c>Object_Merchant.Interact</c>
    /// 经 <see cref="UI_Root"/> 打开（注入商人 + 玩家背包）。Z 键调试重新进货。对齐教程 UI_Merchant。
    /// </summary>
    public class UI_Merchant : MonoBehaviour
    {
        private Inventory_Merchant merchant;
        private Inventory_Player inventory;

        [SerializeField] private UI_ItemSlotParent merchantStockParent;   // 左：货架
        [SerializeField] private UI_ItemSlotParent playerInventoryParent; // 右：玩家背包
        [SerializeField] private TextMeshProUGUI goldText;

        public void SetupMerchantUI(Inventory_Merchant merchant, Inventory_Player inventory)
        {
            this.merchant = merchant;
            this.inventory = inventory;

            if (merchant != null)
            {
                merchant.OnInventoryChange -= UpdateUI;
                merchant.OnInventoryChange += UpdateUI;
            }
            if (inventory != null)
            {
                inventory.OnInventoryChange -= UpdateUI;
                inventory.OnInventoryChange += UpdateUI;
            }

            foreach (var slot in GetComponentsInChildren<UI_MerchantSlot>(true))
                slot.SetMerchant(merchant);

            UpdateUI();
        }

        private void Update()
        {
            // 调试：Z 重新进货，观察随机货架变化
            if (merchant != null && Input.GetKeyDown(KeyCode.Z))
                merchant.FillShopList();
        }

        private void OnDisable()
        {
            if (merchant != null) merchant.OnInventoryChange -= UpdateUI;
            if (inventory != null) inventory.OnInventoryChange -= UpdateUI;
        }

        private void UpdateUI()
        {
            if (merchant == null) return;
            if (merchantStockParent != null) merchantStockParent.UpdateSlots(merchant.itemList);
            if (inventory != null && playerInventoryParent != null) playerInventoryParent.UpdateSlots(inventory.itemList);
            if (goldText != null && inventory != null) goldText.text = "Gold: " + inventory.gold;
        }
    }
}
