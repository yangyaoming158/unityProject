using UnityEngine;
using Game.Core;

namespace Game.Interact
{
    /// <summary>
    /// 商人 NPC：玩家交互打开商店面板（买/卖）。商店逻辑（<c>Inventory_Merchant</c>）/UI 在 §14-C4 接入；此处 C1 先占位。
    /// 对齐教程 Object_Merchant（教程里 Interact 调 ui.merchantUI.SetupMerchantUI 并 SetActive）。
    /// </summary>
    public class Object_Merchant : Object_NPC, IInteractable
    {
        public void Interact()
        {
            // §14-C4：打开商店面板（ui.merchantUI.SetupMerchantUI(merchant, inventory)）。当前为占位。
            Debug.Log("[§14] 与商人交互 —— 商店面板留 C4");
        }
    }
}
