using UnityEngine;
using UnityEngine.EventSystems;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 仓库面板里的格子：点击在玩家背包 ↔ 仓库之间转移这件物品（按住 Ctrl = 整叠）。复用基类的图标/堆叠显示与悬浮提示，
    /// 只改点击行为。<see cref="slotType"/> 决定转移方向：玩家栏的格子 → 入库；仓库/材料堆的格子 → 出库（材料从材料堆出、
    /// 其余从仓库 itemList 出，由 <c>Inventory_Storage.FromStorageToPlayer</c> 按物品类型自动路由）。对齐教程 UI_StorageSlot。
    /// </summary>
    public class UI_StorageSlot : UI_ItemSlot
    {
        private enum StorageSlotType { StorageSlot, PlayerInventorySlot }
        [Space]
        [SerializeField] private StorageSlotType slotType = StorageSlotType.StorageSlot;

        private Inventory_Storage storage;
        public void SetStorage(Inventory_Storage storage) => this.storage = storage;

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (itemInSlot == null || storage == null) return;

            bool transferFullStack = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (slotType == StorageSlotType.PlayerInventorySlot)
                storage.FromPlayerToStorage(itemInSlot, transferFullStack);
            else
                storage.FromStorageToPlayer(itemInSlot, transferFullStack);

            RefreshToolTipAfterAction();
        }
    }
}
