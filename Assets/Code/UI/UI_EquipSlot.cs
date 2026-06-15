using UnityEngine;
using UnityEngine.EventSystems;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 装备槽：UI_ItemSlot 的特化。显示某一 <see cref="slotType"/> 当前装备的物品；点击 = 卸下（UnequipItem）。
    /// 槽位与玩家 equipList 按"索引"对应（顺序须一致），slotType 主要用于命名/空槽占位。对齐教程 UI_EquipSlot。
    /// </summary>
    public class UI_EquipSlot : UI_ItemSlot
    {
        public ItemType slotType;

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (itemInSlot == null || inventory == null) return;
            inventory.UnequipItem(itemInSlot); // 点装备槽 → 卸回背包，移除其属性修饰器
            RefreshToolTipAfterAction();        // 卸下后本槽变空，收起提示
        }

        private void OnValidate()
        {
            gameObject.name = "UI_EquipSlot - " + slotType;
        }
    }
}
