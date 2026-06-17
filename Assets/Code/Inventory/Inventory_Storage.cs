using System.Collections.Generic;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 仓库（铁匠处）：在背包基类之上分两个桶——继承的 <see cref="Inventory_Base.itemList"/> 存非材料物品（武器/护甲/饰品/
    /// 消耗品，受 maxInventorySize 限），新增的 <see cref="materialStash"/> 存材料（无限堆，供 §14-C3 合成消耗）。
    /// 提供玩家背包 ↔ 仓库的逐件/整叠转移。挂在铁匠 NPC 上，玩家交互时由 <c>Object_Blacksmith</c> 注入玩家背包。
    /// 对齐教程 Inventory_Storage，适配本项目 Inventory_Base 的事件钩子（用 TriggerUpdateUI 代替直接 Invoke 事件）。
    /// 合成相关方法（CanCraftItem/CraftItem/GetAvailableAmountOf…）在 §14-C3 接入。
    /// </summary>
    public class Inventory_Storage : Inventory_Base
    {
        public Inventory_Player playerInventory { get; private set; }

        [Space]
        public List<Inventory_Item> materialStash = new List<Inventory_Item>(); // 材料专用无限堆（合成原料池）

        protected override void Awake()
        {
            base.Awake();
            if (playerInventory == null)
                playerInventory = FindFirstObjectByType<Inventory_Player>();
        }

        public void SetInventory(Inventory_Player playerInventory) => this.playerInventory = playerInventory;

        // ---- 玩家背包 → 仓库 ----
        public void FromPlayerToStorage(Inventory_Item item, bool transferFullStack = false)
        {
            if (playerInventory == null || item == null) return;

            bool isMaterial = item.itemData.itemType == ItemType.Material;
            int amount = transferFullStack ? item.stackSize : 1; // 整叠数量在循环前定格（边减边算会提前结束）

            for (int i = 0; i < amount; i++)
            {
                if (playerInventory.itemList.Contains(item) == false) break; // 源已耗尽

                Inventory_Item moved = new Inventory_Item(item.itemData);
                if (isMaterial == false && CanAddItem(moved) == false) break; // 仓库非材料区满，停止

                AddItemToStorage(moved);
                playerInventory.RemoveOneItem(item);
            }

            TriggerUpdateUI();
        }

        // ---- 仓库 → 玩家背包 ----
        public void FromStorageToPlayer(Inventory_Item item, bool transferFullStack = false)
        {
            if (playerInventory == null || item == null) return;

            bool isMaterial = item.itemData.itemType == ItemType.Material;
            int amount = transferFullStack ? item.stackSize : 1;

            for (int i = 0; i < amount; i++)
            {
                List<Inventory_Item> source = isMaterial ? materialStash : itemList;
                if (source.Contains(item) == false) break; // 源已搬空

                Inventory_Item moved = new Inventory_Item(item.itemData);
                if (playerInventory.CanAddItem(moved) == false) break; // 玩家背包满，停止

                playerInventory.AddItem(moved);

                if (isMaterial) RemoveOneFromStash(item);
                else RemoveOneItem(item);
            }

            TriggerUpdateUI();
        }

        // 入库：材料进材料堆，其余进受限的 itemList。
        public void AddItemToStorage(Inventory_Item itemToAdd)
        {
            if (itemToAdd.itemData.itemType == ItemType.Material)
                AddMaterialToStash(itemToAdd);
            else
                AddItem(itemToAdd); // 基类：堆叠感知，触发 OnInventoryChange
        }

        private void AddMaterialToStash(Inventory_Item itemToAdd)
        {
            Inventory_Item stackable = StackableInStash(itemToAdd);
            if (stackable != null) stackable.AddStack();
            else materialStash.Add(itemToAdd);

            TriggerUpdateUI();
        }

        private Inventory_Item StackableInStash(Inventory_Item itemToAdd)
        {
            foreach (var s in materialStash)
                if (s.itemData == itemToAdd.itemData && s.CanAddStack()) return s;
            return null;
        }

        private void RemoveOneFromStash(Inventory_Item itemToRemove)
        {
            Inventory_Item item = materialStash.Find(i => i == itemToRemove);
            if (item == null) return;

            if (item.stackSize > 1) item.RemoveStack();
            else materialStash.Remove(item);

            TriggerUpdateUI();
        }
    }
}
