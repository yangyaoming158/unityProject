using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Game.Core;       // Entity_Stats, StatType
using Game.Inventory;  // Inventory_*, ItemDataSO, EquipmentDataSO, ConsumableItemDataSO, ItemModifier, ItemType

namespace Game.Tests
{
    /// <summary>
    /// §13 背包/装备/物品 EditMode 单元测试：纯逻辑回归网（堆叠尊重 maxStackSize / 装备修饰器往返还原 /
    /// 背包增删与容量 / 消耗品使用减堆叠）。经桥 run_tests(EditMode) 运行。只测确定性逻辑层
    /// （Inventory_Base / Inventory_Item / Stat），装备穿戴的槽位选择/保血量% 等 UI/整合手感由手动试玩验收。
    /// </summary>
    public class InventorySystemTests
    {
        // 测试期间创建的 GameObject / ScriptableObject 统一登记，TearDown 时销毁，避免跨用例泄漏。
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

        private ItemDataSO NewMaterial(string name, int maxStack)
        {
            var d = Track(ScriptableObject.CreateInstance<ItemDataSO>());
            d.itemName = name; d.itemType = ItemType.Material; d.maxStackSize = maxStack;
            return d;
        }

        private EquipmentDataSO NewEquipment(string name, params ItemModifier[] mods)
        {
            var d = Track(ScriptableObject.CreateInstance<EquipmentDataSO>());
            d.itemName = name; d.itemType = ItemType.Weapon; d.maxStackSize = 1; d.modifiers = mods;
            return d;
        }

        private ConsumableItemDataSO NewConsumable(string name, int maxStack, ItemEffect_DataSO effect)
        {
            var d = Track(ScriptableObject.CreateInstance<ConsumableItemDataSO>());
            d.itemName = name; d.itemType = ItemType.Consumable; d.maxStackSize = maxStack; d.itemEffect = effect;
            return d;
        }

        private Inventory_Base NewInventory(int maxSize)
        {
            var go = Track(new GameObject("invTest"));
            var inv = go.AddComponent<Inventory_Base>();
            inv.maxInventorySize = maxSize;
            return inv;
        }

        private Entity_Stats NewStats()
        {
            var go = Track(new GameObject("statsTest"));
            return go.AddComponent<Entity_Stats>();
        }

        // ---------------- 堆叠 ----------------

        [Test]
        public void Stacking_RespectsMaxStackSize_OverflowsToNewEntry()
        {
            var inv = NewInventory(20);
            var ore = NewMaterial("Ore", 3);

            for (int i = 0; i < 4; i++) inv.AddItem(new Inventory_Item(ore)); // 加 4，maxStack=3

            Assert.AreEqual(2, inv.itemList.Count);          // 3 + 1 → 两个条目
            Assert.AreEqual(3, inv.itemList[0].stackSize);   // 第一摞满
            Assert.AreEqual(1, inv.itemList[1].stackSize);   // 溢出到新条目
        }

        [Test]
        public void Stacking_DifferentItemData_DoNotStack()
        {
            var inv = NewInventory(20);
            inv.AddItem(new Inventory_Item(NewMaterial("Ore", 9)));
            inv.AddItem(new Inventory_Item(NewMaterial("Wood", 9))); // 不同 itemData

            Assert.AreEqual(2, inv.itemList.Count);
            Assert.AreEqual(1, inv.itemList[0].stackSize);
            Assert.AreEqual(1, inv.itemList[1].stackSize);
        }

        [Test]
        public void CanAddStack_FalseAtMaxStackSize()
        {
            var ore = NewMaterial("Ore", 2);
            var item = new Inventory_Item(ore); // stack 1
            Assert.IsTrue(item.CanAddStack());
            item.AddStack();                    // stack 2 = max
            Assert.IsFalse(item.CanAddStack());
        }

        [Test]
        public void FindStackable_ReturnsNull_WhenExistingStackFull()
        {
            var inv = NewInventory(20);
            var ore = NewMaterial("Ore", 1); // 不可叠
            inv.AddItem(new Inventory_Item(ore));

            Assert.IsNull(inv.FindStackable(new Inventory_Item(ore)));
        }

        // ---------------- 增删 / 容量 ----------------

        [Test]
        public void AddRemoveItem_UpdatesList()
        {
            var inv = NewInventory(20);
            var item = new Inventory_Item(NewMaterial("Ore", 9));

            inv.AddItem(item);
            Assert.AreEqual(1, inv.itemList.Count);

            inv.RemoveItem(item);
            Assert.AreEqual(0, inv.itemList.Count);
        }

        [Test]
        public void CanAddItem_RespectsCapacity()
        {
            var inv = NewInventory(2);
            Assert.IsTrue(inv.CanAddItem());

            inv.AddItem(new Inventory_Item(NewMaterial("Ore", 1)));
            inv.AddItem(new Inventory_Item(NewMaterial("Wood", 1)));

            Assert.AreEqual(2, inv.itemList.Count);
            Assert.IsFalse(inv.CanAddItem()); // 已满（count == maxInventorySize）
        }

        [Test]
        public void OnInventoryChange_FiresOnAdd()
        {
            var inv = NewInventory(20);
            int fired = 0;
            inv.OnInventoryChange += () => fired++;

            inv.AddItem(new Inventory_Item(NewMaterial("Ore", 9)));
            Assert.AreEqual(1, fired);
        }

        // ---------------- 装备修饰器往返还原 ----------------

        [Test]
        public void Equip_AddThenRemoveModifiers_RoundTrips()
        {
            var stats = NewStats();
            stats.strength.SetBaseValue(0f);

            var sword = NewEquipment("Sword", new ItemModifier { statType = StatType.Strength, value = 5 });
            var item = new Inventory_Item(sword);

            float before = stats.strength.GetValue();
            item.AddModifiers(stats);
            Assert.AreEqual(before + 5f, stats.strength.GetValue(), 1e-3f); // 装备 → +5
            item.RemoveModifiers(stats);
            Assert.AreEqual(before, stats.strength.GetValue(), 1e-3f);      // 卸下 → 还原
        }

        [Test]
        public void Equip_TwoSameEquipment_RemoveOne_LeavesOther()
        {
            var stats = NewStats();
            stats.strength.SetBaseValue(0f);

            var sword = NewEquipment("Sword", new ItemModifier { statType = StatType.Strength, value = 5 });
            var a = new Inventory_Item(sword);
            var b = new Inventory_Item(sword); // 同 SO，但各自 itemId（GUID）独立来源

            a.AddModifiers(stats);
            b.AddModifiers(stats);
            Assert.AreEqual(10f, stats.strength.GetValue(), 1e-3f); // 两件叠加

            a.RemoveModifiers(stats);
            Assert.AreEqual(5f, stats.strength.GetValue(), 1e-3f);  // 只撤 a，b 仍在
        }

        [Test]
        public void Material_HasNoModifiers_AddIsSafeNoOp()
        {
            var stats = NewStats();
            stats.strength.SetBaseValue(7f);

            var item = new Inventory_Item(NewMaterial("Ore", 9)); // 非装备 → modifiers 为 null
            Assert.IsNull(item.modifiers);

            item.AddModifiers(stats);    // 不应抛异常、不应改值
            Assert.AreEqual(7f, stats.strength.GetValue(), 1e-3f);
        }

        // ---------------- 消耗品使用减堆叠 ----------------

        [Test]
        public void Consumable_TryUse_DecrementsStack_ThenRemovesAtZero()
        {
            var inv = NewInventory(20);
            var effect = Track(ScriptableObject.CreateInstance<ItemEffect_DataSO>()); // ExecuteEffect 空实现，无需玩家
            var potion = NewConsumable("Potion", 5, effect);

            var item = new Inventory_Item(potion);
            item.AddStack(); // stack = 2
            inv.AddItem(item);

            inv.TryUseItem(item);
            Assert.AreEqual(1, item.stackSize);     // >1 → 减一层
            Assert.AreEqual(1, inv.itemList.Count);

            inv.TryUseItem(item);
            Assert.AreEqual(0, inv.itemList.Count);  // 最后一层 → 整件移除
        }

        [Test]
        public void Consumable_NoEffect_TryUse_DoesNothing()
        {
            var inv = NewInventory(20);
            var potion = NewConsumable("Potion", 5, null); // itemEffect 为 null
            var item = new Inventory_Item(potion);
            inv.AddItem(item);

            inv.TryUseItem(item); // 无效果 → 提前返回，不减堆叠、不移除
            Assert.AreEqual(1, inv.itemList.Count);
            Assert.AreEqual(1, item.stackSize);
        }
    }
}
