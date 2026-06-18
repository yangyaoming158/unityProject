using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Game.Inventory;

namespace Game.Core
{
    /// <summary>
    /// 掉落管理器（挂在会掉落的实体上，如敌人）：死亡时按各物品稀有度掷骰，产出若干掉落物。
    /// 掉落概率由 <see cref="ItemDataSO.GetDropChance"/>（稀有度反推）决定；命中的候选按稀有度从高到低、
    /// 在 <see cref="maxRarityAmount"/> 预算内贪心选取，单次最多 <see cref="maxItemsToDrop"/> 件。对齐教程 Entity_DropManager。
    /// </summary>
    public class Entity_DropManager : MonoBehaviour
    {
        [SerializeField] private GameObject itemDropPrefab;       // 掉落物预制体（带刚体的 Object_ItemPickup）
        [SerializeField] private ItemListDataSO dropData;         // 该实体的掉落表

        [Header("Drop restrictions")]
        [SerializeField] private int maxRarityAmount = 1200;      // 单次掉落的稀有度预算（越大掉得越多）
        [SerializeField] private int maxItemsToDrop = 3;          // 单次最多掉几件

        public virtual void DropItems()
        {
            if (dropData == null || itemDropPrefab == null) return;

            List<ItemDataSO> itemsToDrop = RollDrops();
            int amountToDrop = Mathf.Min(itemsToDrop.Count, maxItemsToDrop);

            for (int i = 0; i < amountToDrop; i++)
                CreateItemDrop(itemsToDrop[i]);
        }

        protected void CreateItemDrop(ItemDataSO itemToDrop)
        {
            if (itemDropPrefab == null || itemToDrop == null) return;

            GameObject newItem = Instantiate(itemDropPrefab, transform.position, Quaternion.identity);
            newItem.GetComponent<Object_ItemPickup>()?.SetupItem(itemToDrop);
        }

        /// 掷骰选出本次掉落：逐物品按掉落概率掷骰入候选，再交 <see cref="SelectWithinBudget"/> 在稀有度预算内贪心取。
        public List<ItemDataSO> RollDrops()
        {
            List<ItemDataSO> possibleDrops = new List<ItemDataSO>();

            foreach (var item in dropData.itemList)
            {
                if (item == null) continue;
                if (Random.Range(0, 100) <= item.GetDropChance())
                    possibleDrops.Add(item);
            }

            return SelectWithinBudget(possibleDrops, maxRarityAmount);
        }

        /// 在已命中的候选里按稀有度高→低、稀有度预算内贪心选取（纯函数，无随机，便于 §14-C6 单测）。
        public static List<ItemDataSO> SelectWithinBudget(List<ItemDataSO> possibleDrops, float rarityBudget)
        {
            List<ItemDataSO> finalDrops = new List<ItemDataSO>();
            foreach (var item in possibleDrops.OrderByDescending(i => i.itemRarity).ToList())
            {
                if (rarityBudget > item.itemRarity)
                {
                    finalDrops.Add(item);
                    rarityBudget -= item.itemRarity;
                }
            }
            return finalDrops;
        }
    }
}
