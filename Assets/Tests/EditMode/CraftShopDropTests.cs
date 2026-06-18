using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Game.Core;       // Entity_DropManager
using Game.Inventory;  // Inventory_*, ItemDataSO, EquipmentDataSO, ItemType

namespace Game.Tests
{
    /// <summary>
    /// §14 仓库/合成/商店/掉落 EditMode 单元测试：纯逻辑回归网——仓库转移 + 材料堆路由（C2）/ 合成按序扣料
    /// （背包→仓库→材料堆）+ 跨表求和 + "放不下不扣料"守卫（C3）/ 商店买卖金币数学 + 不足守卫（C4）/
    /// 掉落概率公式封顶 + 稀有度预算选取（C5）。经桥 run_tests(EditMode) 运行。只测确定性逻辑层；NPC 交互 / UI /
    /// 掉落物理由手动试玩验收。EditMode 下 Awake 不自动跑，故仓库用 SetInventory 注入、商店货架直接填 itemList。
    /// </summary>
    public class CraftShopDropTests
    {
        private readonly List<Object> _cleanup = new List<Object>();
        private T Track<T>(T o) where T : Object { _cleanup.Add(o); return o; }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _cleanup)
                if (o != null) Object.DestroyImmediate(o);
            _cleanup.Clear();
        }

        // ---------------- 工厂 ----------------

        private ItemDataSO NewMaterial(string name, int maxStack = 99, int price = 0)
        {
            var d = Track(ScriptableObject.CreateInstance<ItemDataSO>());
            d.itemName = name; d.itemType = ItemType.Material; d.maxStackSize = maxStack; d.itemPrice = price;
            return d;
        }

        private EquipmentDataSO NewEquipment(string name, int price = 0)
        {
            var d = Track(ScriptableObject.CreateInstance<EquipmentDataSO>());
            d.itemName = name; d.itemType = ItemType.Weapon; d.maxStackSize = 1; d.itemPrice = price;
            return d;
        }

        private Inventory_Player NewPlayer(int maxSize, int gold)
        {
            var go = Track(new GameObject("playerInvTest"));
            var inv = go.AddComponent<Inventory_Player>();
            inv.maxInventorySize = maxSize;
            inv.gold = gold;
            return inv;
        }

        private Inventory_Storage NewStorage(int maxSize, Inventory_Player player)
        {
            var go = Track(new GameObject("storageTest"));
            var st = go.AddComponent<Inventory_Storage>();
            st.maxInventorySize = maxSize;
            st.SetInventory(player);   // EditMode 不跑 Awake，显式注入玩家背包
            return st;
        }

        private Inventory_Merchant NewMerchant(int maxSize)
        {
            var go = Track(new GameObject("merchantTest"));
            var m = go.AddComponent<Inventory_Merchant>();
            m.maxInventorySize = maxSize;
            return m;
        }

        // 一条配方需求 = 材料 + 数量
        private Inventory_Item Req(ItemDataSO itemData, int amount)
        {
            var r = new Inventory_Item(itemData);
            r.stackSize = amount;
            return r;
        }

        // 列表中某材料的总数量（跨堆叠求和）
        private int CountOf(List<Inventory_Item> list, ItemDataSO data)
        {
            int sum = 0;
            foreach (var it in list) if (it.itemData == data) sum += it.stackSize;
            return sum;
        }

        // ---------------- C2 仓库转移 / 材料堆路由 ----------------

        [Test]
        public void Storage_FromPlayer_Material_GoesToStash_NotItemList()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");
            var item = new Inventory_Item(ore);
            player.AddItem(item);

            storage.FromPlayerToStorage(item);

            Assert.AreEqual(0, player.itemList.Count);        // 玩家失去
            Assert.AreEqual(1, storage.materialStash.Count);  // 进材料堆
            Assert.AreEqual(0, storage.itemList.Count);       // 不进受限 itemList
        }

        [Test]
        public void Storage_FromPlayer_NonMaterial_GoesToItemList()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var sword = NewEquipment("Sword");
            var item = new Inventory_Item(sword);
            player.AddItem(item);

            storage.FromPlayerToStorage(item);

            Assert.AreEqual(0, player.itemList.Count);
            Assert.AreEqual(1, storage.itemList.Count);       // 非材料进 itemList
            Assert.AreEqual(0, storage.materialStash.Count);
        }

        [Test]
        public void Storage_FullStack_RoundTrips_BothDirections()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");
            var item = new Inventory_Item(ore); item.stackSize = 3;
            player.AddItem(item);

            storage.FromPlayerToStorage(item, true);          // 整叠入库
            Assert.AreEqual(0, player.itemList.Count);
            Assert.AreEqual(3, CountOf(storage.materialStash, ore)); // 3 件叠成一摞

            var stashItem = storage.materialStash[0];
            storage.FromStorageToPlayer(stashItem, true);     // 整叠取回
            Assert.AreEqual(0, storage.materialStash.Count);
            Assert.AreEqual(3, CountOf(player.itemList, ore));
        }

        // ---------------- C3 合成：按序扣料 + 跨表求和 + 守卫 ----------------

        [Test]
        public void Craft_GetAvailableAmount_SumsBackpackAndStash()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");

            var inBag = new Inventory_Item(ore); inBag.stackSize = 2; player.AddItem(inBag);
            var inStash = new Inventory_Item(ore); inStash.stackSize = 3; storage.materialStash.Add(inStash);

            Assert.AreEqual(5, storage.GetAvailableAmountOf(ore)); // 背包 2 + 材料堆 3
        }

        [Test]
        public void Craft_ConsumesBackpackFirst_ThenStash_AddsProduct()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");

            var inBag = new Inventory_Item(ore); inBag.stackSize = 2; player.AddItem(inBag);
            var inStash = new Inventory_Item(ore); inStash.stackSize = 3; storage.materialStash.Add(inStash);

            var sword = NewEquipment("Sword");
            sword.craftRecipe = new[] { Req(ore, 3) };

            Assert.IsTrue(storage.CanCraftItem(sword));
            Assert.IsTrue(storage.CraftItem(sword));

            Assert.AreEqual(0, CountOf(player.itemList, ore));        // 背包 2 个先被吃光
            Assert.AreEqual(2, CountOf(storage.materialStash, ore));  // 再从材料堆扣 1（剩 2）
            Assert.AreEqual(1, CountOf(player.itemList, sword));      // 产物入背包
        }

        [Test]
        public void Craft_InsufficientMaterials_CannotCraft()
        {
            var player = NewPlayer(20, 0);
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");
            var inStash = new Inventory_Item(ore); inStash.stackSize = 2; storage.materialStash.Add(inStash);

            var sword = NewEquipment("Sword");
            sword.craftRecipe = new[] { Req(ore, 3) }; // 需 3，只有 2

            Assert.IsFalse(storage.CanCraftItem(sword));
            Assert.IsFalse(storage.CraftItem(sword));
            Assert.AreEqual(2, CountOf(storage.materialStash, ore)); // 未扣料
        }

        [Test]
        public void Craft_BackpackFull_DoesNotConsumeMaterials()
        {
            var player = NewPlayer(1, 0);  // 背包只 1 格
            var storage = NewStorage(24, player);
            var ore = NewMaterial("Ore");
            var inStash = new Inventory_Item(ore); inStash.stackSize = 3; storage.materialStash.Add(inStash);

            player.AddItem(new Inventory_Item(NewEquipment("Filler"))); // 占满唯一格

            var sword = NewEquipment("Sword");
            sword.craftRecipe = new[] { Req(ore, 3) };

            Assert.IsTrue(storage.CanCraftItem(sword));               // 材料够
            Assert.IsFalse(storage.CraftItem(sword));                 // 但产物放不下 → 失败
            Assert.AreEqual(3, CountOf(storage.materialStash, ore));  // 关键：未扣料（先验放得下再扣）
        }

        // ---------------- C4 商店买卖金币数学 + 守卫 ----------------

        [Test]
        public void Shop_Buy_DeductsGold_MovesItemToBackpack()
        {
            var player = NewPlayer(20, 150);
            var merchant = NewMerchant(12);
            var sword = NewEquipment("Sword", 100); // buyPrice 100
            var stock = new Inventory_Item(sword);
            merchant.itemList.Add(stock);

            merchant.TryBuyItem(stock, player);

            Assert.AreEqual(50, player.gold);                 // 150-100
            Assert.AreEqual(1, CountOf(player.itemList, sword));
            Assert.AreEqual(0, merchant.itemList.Count);      // 货架该件售空
        }

        [Test]
        public void Shop_Buy_InsufficientGold_NoPurchase()
        {
            var player = NewPlayer(20, 50);
            var merchant = NewMerchant(12);
            var sword = NewEquipment("Sword", 100);
            var stock = new Inventory_Item(sword);
            merchant.itemList.Add(stock);

            merchant.TryBuyItem(stock, player);

            Assert.AreEqual(50, player.gold);                 // 金币不变
            Assert.AreEqual(0, player.itemList.Count);        // 没买到
            Assert.AreEqual(1, merchant.itemList.Count);      // 货架仍在
        }

        [Test]
        public void Shop_Sell_AddsGold_RemovesFromBackpack()
        {
            var player = NewPlayer(20, 0);
            var merchant = NewMerchant(12);
            var sword = NewEquipment("Sword", 100); // sellPrice = 100 × 0.35 = 35
            var item = new Inventory_Item(sword);
            player.AddItem(item);

            merchant.TrySellItem(item, player);

            Assert.AreEqual(35, player.gold);                 // +RoundToInt(35)
            Assert.AreEqual(0, player.itemList.Count);
        }

        [Test]
        public void Shop_BuyFullStack_DeductsPerUnit()
        {
            var player = NewPlayer(20, 100);
            var merchant = NewMerchant(12);
            var ore = NewMaterial("Ore", 99, 10);  // 每个 10 金币（材料，无仓库 → 进背包）
            var stock = new Inventory_Item(ore); stock.stackSize = 3;
            merchant.itemList.Add(stock);

            merchant.TryBuyItem(stock, player, true); // 整叠 3

            Assert.AreEqual(70, player.gold);                 // 100 - 30
            Assert.AreEqual(3, CountOf(player.itemList, ore));
            Assert.AreEqual(0, merchant.itemList.Count);
        }

        // ---------------- C5 掉落概率公式 + 稀有度预算选取 ----------------

        [Test]
        public void DropChance_CapsAtMaxDropChance()
        {
            var d = NewMaterial("Common");
            d.itemRarity = 100; d.maxDropChance = 65f;
            // (1000-100+1)/1000*100 = 90.1 → 封顶 65
            Assert.AreEqual(65f, d.GetDropChance(), 1e-3f);
        }

        [Test]
        public void DropChance_FormulaBelowCap()
        {
            var d = NewMaterial("Uncommon");
            d.itemRarity = 500; d.maxDropChance = 100f;
            // (1000-500+1)/1000*100 = 50.1
            Assert.AreEqual(50.1f, d.GetDropChance(), 1e-2f);
        }

        [Test]
        public void SelectWithinBudget_SortsByRarityDesc_AndRespectsBudget()
        {
            var a = NewMaterial("A"); a.itemRarity = 850;
            var b = NewMaterial("B"); b.itemRarity = 500;
            var c = NewMaterial("C"); c.itemRarity = 100;
            var pool = new List<ItemDataSO> { c, a, b }; // 乱序输入

            var result = Entity_DropManager.SelectWithinBudget(pool, 1200f);

            // 排序后 A(850) 取→预算 350；B(500) 跳过(350<500)；C(100) 取→预算 250
            Assert.AreEqual(2, result.Count);
            Assert.AreSame(a, result[0]);
            Assert.AreSame(c, result[1]);
        }

        [Test]
        public void SelectWithinBudget_StrictGreaterThan_BoundaryExcludes()
        {
            var c = NewMaterial("C"); c.itemRarity = 100;
            var pool = new List<ItemDataSO> { c };

            Assert.AreEqual(0, Entity_DropManager.SelectWithinBudget(pool, 100f).Count); // 100>100 为假 → 不取
            Assert.AreEqual(1, Entity_DropManager.SelectWithinBudget(pool, 101f).Count); // 101>100 → 取
        }
    }
}
