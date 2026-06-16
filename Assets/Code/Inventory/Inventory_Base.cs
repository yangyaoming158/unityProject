using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 背包基类（MonoBehaviour）：持物品列表 + 增删 / 堆叠 / 使用消耗品；任何变更广播 <see cref="OnInventoryChange"/>
    /// 供 UI 刷新。玩家背包 <see cref="Inventory_Player"/> 继承它再加装备槽。对齐教程 Inventory_Base。
    /// </summary>
    public class Inventory_Base : MonoBehaviour
    {
        public event Action OnInventoryChange;

        public int maxInventorySize = 10;
        public List<Inventory_Item> itemList = new List<Inventory_Item>();

        protected virtual void Awake() { }

        public bool CanAddItem() => itemList.Count < maxInventorySize;

        /// 堆叠感知容量检查：有同种可叠的格子、或还有空位都算能放（仓库/商店转移、拾取用）。
        public bool CanAddItem(Inventory_Item itemToAdd)
            => FindStackable(itemToAdd) != null || itemList.Count < maxInventorySize;

        /// 找一个"同种且还能再叠"的已有物品（用于堆叠）；没有返回 null。
        public Inventory_Item FindStackable(Inventory_Item itemToAdd)
        {
            List<Inventory_Item> stackables = itemList.FindAll(i => i.itemData == itemToAdd.itemData);
            foreach (var s in stackables)
                if (s.CanAddStack()) return s;
            return null;
        }

        public void AddItem(Inventory_Item itemToAdd)
        {
            Inventory_Item stackable = FindStackable(itemToAdd);
            if (stackable != null) stackable.AddStack();
            else itemList.Add(itemToAdd);

            OnInventoryChange?.Invoke();
        }

        public void RemoveItem(Inventory_Item itemToRemove)
        {
            itemList.Remove(itemToRemove);
            OnInventoryChange?.Invoke();
        }

        /// 移除一层：堆叠 >1 减一层，否则整件移除（仓库/商店逐件转移用）。
        public void RemoveOneItem(Inventory_Item itemToRemove)
        {
            Inventory_Item item = itemList.Find(i => i == itemToRemove);
            if (item == null) return;

            if (item.stackSize > 1) item.RemoveStack();
            else itemList.Remove(item);

            OnInventoryChange?.Invoke();
        }

        /// 移除整叠（掉落、整组转移用）。先存堆叠数再循环——教程直接用 itemToRemove.stackSize 作循环上界，
        /// 会随 RemoveStack 递减而提前结束（只移除一半），此处修正。
        public void RemoveFullStack(Inventory_Item itemToRemove)
        {
            int count = itemToRemove.stackSize;
            for (int i = 0; i < count; i++)
                RemoveOneItem(itemToRemove);
        }

        /// 使用消耗品：执行其效果，堆叠>1 减一层、否则整件移除。
        public void TryUseItem(Inventory_Item itemToUse)
        {
            Inventory_Item consumable = itemList.Find(i => i == itemToUse);
            if (consumable == null || consumable.itemEffect == null) return;

            consumable.itemEffect.ExecuteEffect();

            if (consumable.stackSize > 1) consumable.RemoveStack();
            else RemoveItem(consumable);

            OnInventoryChange?.Invoke();
        }

        public Inventory_Item FindItem(ItemDataSO itemData) => itemList.Find(i => i.itemData == itemData);

        public void TriggerUpdateUI() => OnInventoryChange?.Invoke();
    }
}
