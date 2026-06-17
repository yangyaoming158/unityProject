using System.Collections.Generic;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 玩家背包：在背包基础上加装备槽。装备时把物品的修饰器/效果加到玩家属性，卸下还原；换装前后保留血量百分比
    /// （装备可能改最大生命，按比例保留避免突兀掉血/回血）。挂在 Player 预制体根上（与 Player_SkillManager 平级）。
    /// 对齐教程 Inventory_Player，适配本项目 Player/Entity_Stats/Entity_Health。
    /// </summary>
    public class Inventory_Player : Inventory_Base
    {
        public int gold = 10000;   // §14 金币：商店买卖增减（HUD 显示留 §15；存档留 §16）

        // Player 在 Game.Player 命名空间，从 Game.Inventory 引用须全限定（否则解析为命名空间，见 CLAUDE.md）
        private Game.Player.Player player;

        public List<Inventory_EquipmentSlot> equipList = new List<Inventory_EquipmentSlot>();

        public Inventory_Storage storage { get; private set; } // §14 仓库（铁匠处）：合成消耗材料时跨背包/仓库/材料堆求和需要

        protected override void Awake()
        {
            base.Awake();
            player = GetComponent<Game.Player.Player>();
            storage = FindFirstObjectByType<Inventory_Storage>();
        }

        /// 尝试装备：先找同类型的空槽装上；没有空槽则替换该类型第一个槽。
        public void TryEquipItem(Inventory_Item item)
        {
            Inventory_Item inventoryItem = FindItem(item.itemData);
            if (inventoryItem == null) return;

            List<Inventory_EquipmentSlot> matchingSlots = equipList.FindAll(s => s.slotType == item.itemData.itemType);
            if (matchingSlots.Count == 0) return;

            foreach (var slot in matchingSlots)
            {
                if (slot.HasItem() == false)
                {
                    EquipItem(inventoryItem, slot);
                    return;
                }
            }

            Inventory_EquipmentSlot slotToReplace = matchingSlots[0];
            UnequipItem(slotToReplace.equipedItem, true);
            EquipItem(inventoryItem, slotToReplace);
        }

        private void EquipItem(Inventory_Item itemToEquip, Inventory_EquipmentSlot slot)
        {
            float savedHealthPercent = player.Health != null ? player.Health.GetHealthPercent() : 1f;

            slot.equipedItem = itemToEquip;
            itemToEquip.AddModifiers(player.Stats);
            itemToEquip.AddItemEffect(player);

            if (player.Health != null) player.Health.SetHealthToPercent(savedHealthPercent);
            RemoveItem(itemToEquip);
        }

        public void UnequipItem(Inventory_Item itemToUnequip, bool replacingItem = false)
        {
            if (itemToUnequip == null) return;
            if (CanAddItem() == false && replacingItem == false)
            {
                Debug.Log("背包已满，无法卸下装备");
                return;
            }

            float savedHealthPercent = player.Health != null ? player.Health.GetHealthPercent() : 1f;

            Inventory_EquipmentSlot slot = equipList.Find(s => s.equipedItem == itemToUnequip);
            if (slot != null) slot.equipedItem = null;

            itemToUnequip.RemoveModifiers(player.Stats);
            itemToUnequip.RemoveItemEffect();

            if (player.Health != null) player.Health.SetHealthToPercent(savedHealthPercent);
            AddItem(itemToUnequip);
        }
    }
}
