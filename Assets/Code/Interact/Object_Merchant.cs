using UnityEngine;
using Game.Core;
using Game.Inventory;

namespace Game.Interact
{
    /// <summary>
    /// 商人 NPC：玩家交互打开商店面板（金币买/卖）。商店组件 <see cref="Inventory_Merchant"/> 挂在本物体上，
    /// 交互时把商人 + 玩家背包注入商店面板；玩家离开触发器自动关。对齐教程 Object_Merchant。
    /// </summary>
    public class Object_Merchant : Object_NPC, IInteractable
    {
        private Inventory_Merchant merchant;

        protected override void Awake()
        {
            base.Awake();
            merchant = GetComponent<Inventory_Merchant>();
        }

        public void Interact()
        {
            if (ui == null || merchant == null) return;

            Inventory_Player playerInventory = player != null ? player.GetComponent<Inventory_Player>() : null;
            ui.OpenMerchantUI(merchant, playerInventory);
        }

        protected override void OnTriggerExit2D(Collider2D collision)
        {
            base.OnTriggerExit2D(collision);
            if (collision.GetComponent<Inventory_Base>() == null) return; // 只对玩家离开收面板
            if (ui != null) ui.CloseMerchantUI();
        }
    }
}
