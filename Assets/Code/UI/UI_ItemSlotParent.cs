using System.Collections.Generic;
using UnityEngine;
using Game.Inventory;

namespace Game.UI
{
    /// <summary>
    /// 可复用的"物品格容器"：把一个 <see cref="Inventory_Item"/> 列表按顺序映射到自己的子 <see cref="UI_ItemSlot"/> 上，
    /// 多出来的格子清空。仓库 / 合成 / 商店面板都用它装一栏物品（取代 §13 UI_Inventory 内联遍历的写法）。
    /// 对齐教程 UI_ItemSlotParent。
    /// </summary>
    public class UI_ItemSlotParent : MonoBehaviour
    {
        private UI_ItemSlot[] itemSlots;

        private void Awake() => CacheSlots();

        // 懒缓存：面板可能初始 inactive（Awake 不跑），首次 UpdateSlots 时再补缓存。
        private void CacheSlots()
        {
            if (itemSlots == null || itemSlots.Length == 0)
                itemSlots = GetComponentsInChildren<UI_ItemSlot>(true);
        }

        public void UpdateSlots(List<Inventory_Item> itemList)
        {
            CacheSlots();
            if (itemSlots == null || itemList == null) return;

            for (int i = 0; i < itemSlots.Length; i++)
                itemSlots[i].UpdateSlot(i < itemList.Count ? itemList[i] : null);
        }
    }
}
