using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 默认属性预设：一份资产对应一类实体（玩家 / 骷髅各一份），在 Entity_Stats.Awake 时注入基础值。
    /// 把"初始数值"从场景/预制体里抽到资产中，便于集中平衡（对齐本项目 ScriptableStats / EnemyStats 的用法）。
    /// 对齐教程的默认属性配置。
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultStats", menuName = "Game/Default Stats")]
    public class DefaultStatSetupSO : ScriptableObject
    {
        [Header("Major")]
        public float strength;
        public float agility;
        public float intelligence;
        public float vitality;

        [Header("Offense")]
        public float damage = 10;
        public float critChance = 5;     // %
        public float critPower = 150;    // %
        public float attackSpeed = 1;

        [Header("Offense - Elemental")]
        public float fireDamage;
        public float iceDamage;
        public float lightningDamage;

        [Header("Defense")]
        public float maxHealth = 100;
        public float healthRegen = 1;    // 每秒
        public float armor;
        public float evasion = 5;        // %

        [Header("Resistance")]
        public float fireResistance;      // %
        public float iceResistance;       // %
        public float lightningResistance; // %

        /// 把本预设的基础值写入目标 Entity_Stats 的各 Stat。
        public void ApplyTo(Entity_Stats stats)
        {
            if (stats == null) return;

            stats.strength.SetBaseValue(strength);
            stats.agility.SetBaseValue(agility);
            stats.intelligence.SetBaseValue(intelligence);
            stats.vitality.SetBaseValue(vitality);

            stats.damage.SetBaseValue(damage);
            stats.critChance.SetBaseValue(critChance);
            stats.critPower.SetBaseValue(critPower);
            stats.attackSpeed.SetBaseValue(attackSpeed);

            stats.fireDamage.SetBaseValue(fireDamage);
            stats.iceDamage.SetBaseValue(iceDamage);
            stats.lightningDamage.SetBaseValue(lightningDamage);

            stats.maxHealth.SetBaseValue(maxHealth);
            stats.healthRegen.SetBaseValue(healthRegen);
            stats.armor.SetBaseValue(armor);
            stats.evasion.SetBaseValue(evasion);

            stats.fireResistance.SetBaseValue(fireResistance);
            stats.iceResistance.SetBaseValue(iceResistance);
            stats.lightningResistance.SetBaseValue(lightningResistance);
        }
    }
}
