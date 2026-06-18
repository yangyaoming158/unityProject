using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Inventory;

namespace Game.Player
{
    /// <summary>
    /// 玩家掉落管理器（继承 <see cref="Entity_DropManager"/>）：玩家死亡时按概率掉落背包 / 已装备的物品。
    /// 默认不挂在玩家身上（本作单场景、死亡即重载，掉落多半捡不回）——保留此类以对齐教程并备 §16 存档 / 死亡惩罚设计。
    /// 需要时把它挂到玩家根上、并在 Player.EnterDeath 里调 DropItems()。对齐教程 Player_DropManager。
    /// </summary>
    public class Player_DropManager : Entity_DropManager
    {
        [Header("PLAYER drop details")]
        [Range(0, 100)][SerializeField] private float chanceToLooseItem = 90f;
        private Inventory_Player inventory;

        private void Awake()
        {
            inventory = GetComponent<Inventory_Player>();
        }

        public override void DropItems()
        {
            if (inventory == null) return;

            // 先拷贝列表再遍历：掉落过程会改动原列表（移除整叠 / 卸装），避免遍历中修改集合
            List<Inventory_Item> inventoryCopy = new List<Inventory_Item>(inventory.itemList);
            List<Inventory_EquipmentSlot> equipCopy = new List<Inventory_EquipmentSlot>(inventory.equipList);

            foreach (var item in inventoryCopy)
            {
                if (Random.Range(0, 100) < chanceToLooseItem)
                {
                    CreateItemDrop(item.itemData);
                    inventory.RemoveFullStack(item);
                }
            }

            foreach (var equip in equipCopy)
            {
                if (equip.HasItem() && Random.Range(0, 100) < chanceToLooseItem)
                {
                    Inventory_Item item = equip.GetEquipedItem();
                    CreateItemDrop(item.itemData);
                    inventory.UnequipItem(item);
                    inventory.RemoveFullStack(item);
                }
            }
        }
    }
}
