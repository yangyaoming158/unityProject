using NUnit.Framework;
using UnityEngine;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// §09 属性系统 EditMode 单元测试：纯逻辑回归网（脏标缓存 / 暴击区间 / 护甲·抗性·闪避封顶 /
    /// 元素取最高+另两半值 / 体力反哺生命）。经桥 run_tests(EditMode) 运行，取代临时的 Stat Self-Test 菜单。
    /// 只测确定性逻辑；移动/手感/时序由手动试玩验收。
    /// </summary>
    public class StatSystemTests
    {
        // ---------------- Stat（纯类） ----------------

        [Test]
        public void Stat_BaseValue_Returns()
        {
            var s = new Stat(10f);
            Assert.AreEqual(10f, s.GetValue(), 1e-4f);
        }

        [Test]
        public void Stat_AddModifier_IncreasesValue()
        {
            var s = new Stat(10f);
            s.AddModifier(5f, "test");
            Assert.AreEqual(15f, s.GetValue(), 1e-4f);
        }

        [Test]
        public void Stat_RemoveModifierBySource_RevertsOnlyThatSource()
        {
            var s = new Stat(10f);
            s.AddModifier(5f, "gearA");
            s.AddModifier(3f, "gearB");
            s.RemoveModifier("gearA");
            Assert.AreEqual(13f, s.GetValue(), 1e-4f); // 仅移除 gearA 的 +5
        }

        [Test]
        public void Stat_DirtyCache_RecomputesAfterBaseChange()
        {
            var s = new Stat(10f);
            Assert.AreEqual(10f, s.GetValue(), 1e-4f); // 先取值，填充缓存
            s.SetBaseValue(20f);
            Assert.AreEqual(20f, s.GetValue(), 1e-4f); // 置脏后应重算
        }

        // ---------------- Entity_Stats（派生值公式） ----------------

        private static Entity_Stats NewStats()
        {
            var go = new GameObject("statsTest");
            return go.AddComponent<Entity_Stats>();
        }

        private static void Cleanup(Entity_Stats s) => Object.DestroyImmediate(s.gameObject);

        [Test]
        public void MaxHealth_VitalityReinforcement()
        {
            var s = NewStats();
            s.maxHealth.SetBaseValue(100f);
            s.vitality.SetBaseValue(10f);
            Assert.AreEqual(150f, s.GetMaxHealth(), 1e-3f); // 100 + 10×5
            Cleanup(s);
        }

        [Test]
        public void ArmorMitigation_20Armor_About16Point7Percent()
        {
            var s = NewStats();
            s.armor.SetBaseValue(20f);
            Assert.AreEqual(20f / 120f, s.GetArmorMitigation(), 1e-4f);
            Cleanup(s);
        }

        [Test]
        public void ArmorMitigation_CappedAt85Percent()
        {
            var s = NewStats();
            s.armor.SetBaseValue(100000f);
            Assert.AreEqual(0.85f, s.GetArmorMitigation(), 1e-4f);
            Cleanup(s);
        }

        [Test]
        public void Resistance_CappedAt75Percent()
        {
            var s = NewStats();
            s.intelligence.SetBaseValue(0f);
            s.fireResistance.SetBaseValue(200f);
            Assert.AreEqual(0.75f, s.GetResistance(ElementType.Fire), 1e-4f);
            Cleanup(s);
        }

        [Test]
        public void Evasion_CappedAt85Percent()
        {
            var s = NewStats();
            s.agility.SetBaseValue(0f);
            s.evasion.SetBaseValue(200f);
            Assert.AreEqual(0.85f, s.GetEvasion(), 1e-4f);
            Cleanup(s);
        }

        [Test]
        public void ElementalDamage_PicksHighest_AddsHalfOfOthers()
        {
            var s = NewStats();
            s.intelligence.SetBaseValue(0f);
            s.fireDamage.SetBaseValue(10f);
            s.iceDamage.SetBaseValue(4f);
            s.lightningDamage.SetBaseValue(0f);

            float dmg = s.GetElementalDamage(out ElementType el);
            Assert.AreEqual(ElementType.Fire, el);     // 最高 = 火
            Assert.AreEqual(12f, dmg, 1e-3f);          // 10 + 冰4×0.5 + 雷0 = 12
            Cleanup(s);
        }

        [Test]
        public void ElementalDamage_NoElement_ReturnsNone()
        {
            var s = NewStats();
            s.fireDamage.SetBaseValue(0f);
            s.iceDamage.SetBaseValue(0f);
            s.lightningDamage.SetBaseValue(0f);

            float dmg = s.GetElementalDamage(out ElementType el);
            Assert.AreEqual(ElementType.None, el);
            Assert.AreEqual(0f, dmg, 1e-4f);
            Cleanup(s);
        }

        [Test]
        public void PhysicalDamage_NonCritIsBase_CritIsBaseTimesCritPower()
        {
            var s = NewStats();
            s.strength.SetBaseValue(0f);
            s.agility.SetBaseValue(0f);
            s.damage.SetBaseValue(15f);
            s.critChance.SetBaseValue(50f);  // 50% 让两种分支都能采到
            s.critPower.SetBaseValue(200f);  // 2 倍

            for (int i = 0; i < 300; i++)
            {
                float d = s.GetPhysicalDamage(out bool crit);
                if (crit) Assert.AreEqual(30f, d, 1e-3f); // 15×2
                else Assert.AreEqual(15f, d, 1e-3f);
            }
            Cleanup(s);
        }

        [Test]
        public void ElementalScaleFactor_ScalesResult()
        {
            var s = NewStats();
            s.intelligence.SetBaseValue(0f);
            s.fireDamage.SetBaseValue(10f);

            float full = s.GetElementalDamage(out _, 1f);
            float scaled = s.GetElementalDamage(out _, 0.6f);
            Assert.AreEqual(full * 0.6f, scaled, 1e-3f); // 普攻 ×0.6
            Cleanup(s);
        }

        // ---------------- AttackData / ElementalEffectData（§11.8 技能伤害数据包） ----------------

        [Test]
        public void AttackData_Physical_ScaledByDamageScale()
        {
            var s = NewStats();
            s.strength.SetBaseValue(0f);
            s.agility.SetBaseValue(0f);
            s.damage.SetBaseValue(15f);
            s.critChance.SetBaseValue(0f); // 关掉暴击 → 结果确定

            var data = s.GetAttackData(new DamageScaleData { physical = 2f, elemental = 0f });
            Assert.AreEqual(30f, data.physicalDamage, 1e-3f); // 15 × 2
            Assert.IsFalse(data.isCrit);
            Cleanup(s);
        }

        [Test]
        public void AttackData_Elemental_ScaledAndPicksElement()
        {
            var s = NewStats();
            s.intelligence.SetBaseValue(0f);
            s.fireDamage.SetBaseValue(10f);

            var data = s.GetAttackData(new DamageScaleData { physical = 1f, elemental = 0.6f });
            Assert.AreEqual(ElementType.Fire, data.element);
            Assert.AreEqual(6f, data.elementalDamage, 1e-3f); // 10 × 0.6
            Cleanup(s);
        }

        [Test]
        public void ElementalEffectData_BurnShock_ScaleFromStats()
        {
            var s = NewStats();
            s.fireDamage.SetBaseValue(10f);
            s.lightningDamage.SetBaseValue(4f);

            var scale = new DamageScaleData
            {
                burnDamageScale = 0.8f,
                shockDamageScale = 2.5f,
                shockCharge = 0.4f,
                burnDuration = 3f,
                chillSlowMultiplier = 0.5f,
            };
            var effect = new ElementalEffectData(s, scale);
            Assert.AreEqual(8f, effect.totalBurnDamage, 1e-3f);  // 火 10 × 0.8
            Assert.AreEqual(10f, effect.shockDamage, 1e-3f);     // 雷 4 × 2.5
            Assert.AreEqual(0.4f, effect.shockCharge, 1e-4f);
            Assert.AreEqual(3f, effect.burnDuration, 1e-4f);
            Assert.AreEqual(0.5f, effect.chillSlowMultiplier, 1e-4f);
            Cleanup(s);
        }
    }
}
