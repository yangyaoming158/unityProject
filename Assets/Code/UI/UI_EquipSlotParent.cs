using System.Collections.Generic;
using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 装备槽容器：把玩家 equipList 按索引刷到子 UI_EquipSlot 上（子槽顺序须与 equipList 一致）。
    /// 由 UI_Inventory.UpdateUI 调用。对齐教程 UI_EquipSlotParent。
    /// </summary>
    public class UI_EquipSlotParent : MonoBehaviour
    {
        private UI_EquipSlot[] equipSlots;

        public void UpdateEquipmentSlots(List<Inventory_EquipmentSlot> equipList)
        {
            if (equipSlots == null)
                equipSlots = GetComponentsInChildren<UI_EquipSlot>(true);

            for (int i = 0; i < equipSlots.Length && i < equipList.Count; i++)
            {
                var playerEquipSlot = equipList[i];
                equipSlots[i].UpdateSlot(playerEquipSlot.HasItem() ? playerEquipSlot.equipedItem : null);
            }
        }
    }
}
