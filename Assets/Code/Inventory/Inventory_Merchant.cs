using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 商人（NPC）：在背包基类之上当"货架"。开局从 <see cref="shopData"/> 随机进货（每件随机堆叠量）；玩家用金币
    /// （<see cref="Inventory_Player.gold"/>）在此买卖——买入扣金币、卖出加金币（卖价 = 买价×0.35，见 Inventory_Item）。
    /// 买入材料若玩家有仓库则直接进材料堆（无限），否则进背包。挂在商人 NPC 上。对齐教程 Inventory_Merchant。
    /// </summary>
    public class Inventory_Merchant : Inventory_Base
    {
        [Space]
        [SerializeField] private ItemListDataSO shopData; // 可进货的物品池

        protected override void Awake()
        {
            base.Awake();
            FillShopList();
        }

        /// 随机进货：清空货架，按 shopData 逐件上架，堆叠量在该物品 min/maxStackSizeAtShop 间随机。
        public void FillShopList()
        {
            itemList.Clear();
            if (shopData == null || shopData.itemList == null) { TriggerUpdateUI(); return; }

            foreach (var data in shopData.itemList)
            {
                if (data == null || itemList.Count >= maxInventorySize) continue;
                var item = new Inventory_Item(data);
                int max = Mathf.Max(data.minStackSizeAtShop, data.maxStackSizeAtShop);
                item.stackSize = Mathf.Max(1, Random.Range(data.minStackSizeAtShop, max + 1));
                itemList.Add(item);
            }
            TriggerUpdateUI();
        }

        // ---- 买（玩家 ← 商人）----
        public void TryBuyItem(Inventory_Item item, Inventory_Player player, bool fullStack = false)
        {
            if (item == null || player == null) return;

            bool isMaterial = item.itemData.itemType == ItemType.Material;
            int amount = fullStack ? item.stackSize : 1;

            for (int i = 0; i < amount; i++)
            {
                if (itemList.Contains(item) == false) break;       // 货架已售空该件
                if (player.gold < item.buyPrice) break;            // 金币不够

                Inventory_Item bought = new Inventory_Item(item.itemData);

                if (isMaterial && player.storage != null)
                {
                    player.gold -= item.buyPrice;
                    player.storage.AddItemToStorage(bought);       // 材料直接进材料堆（无限）
                    RemoveOneItem(item);
                }
                else
                {
                    if (player.CanAddItem(bought) == false) break; // 背包放不下
                    player.gold -= item.buyPrice;
                    player.AddItem(bought);
                    RemoveOneItem(item);
                }
            }

            TriggerUpdateUI();
        }

        // ---- 卖（玩家 → 商人）----
        public void TrySellItem(Inventory_Item item, Inventory_Player player, bool fullStack = false)
        {
            if (item == null || player == null) return;

            int amount = fullStack ? item.stackSize : 1;

            for (int i = 0; i < amount; i++)
            {
                if (player.itemList.Contains(item) == false) break;
                player.gold += Mathf.RoundToInt(item.sellPrice);
                player.RemoveOneItem(item);
            }

            TriggerUpdateUI();
        }
    }
}
