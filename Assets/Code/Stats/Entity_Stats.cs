using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 实体的战斗属性集合（主属性 / 攻击 / 防御 / 抗性），与 Entity_Health、Entity_Combat 平级挂在实体根上。
    /// 数值由若干可被修饰的 <see cref="Stat"/> 组成；对外只暴露"派生值"方法（GetMaxHealth / GetPhysicalDamage…），
    /// 攻击与受击管线只读这些方法，不直接碰裸 Stat。基础值由 <see cref="DefaultStatSetupSO"/> 在 Awake 注入。
    /// 对齐教程 Entity_Stats，但套用本项目"SO 数值 + 组件拆分"的范式。
    /// </summary>
    /// <remarks>
    /// [DefaultExecutionOrder(-100)]：属性是其它组件的数据依赖，必须最先初始化。
    /// 否则若 Entity_Health.Awake 早于本组件 Awake 执行，会在 SO 注入前读到 maxHealth 的
    /// 内联默认值（100），导致设了 SO 的最大生命也不生效（血量被锁死）。
    /// </remarks>
    [DefaultExecutionOrder(-100)]
    public class Entity_Stats : MonoBehaviour
    {
        [Tooltip("默认属性预设：Awake 时把基础值注入下面各 Stat（玩家/骷髅各一份资产）")]
        [SerializeField] private DefaultStatSetupSO defaultStatSetup;

        [Header("Major")]
        public Stat strength = new Stat();       // 力量：+物理伤害
        public Stat agility = new Stat();        // 敏捷：+闪避 / +暴击率
        public Stat intelligence = new Stat();   // 智力：+元素伤害 / +元素抗性
        public Stat vitality = new Stat();       // 体力：+最大生命

        [Header("Offense")]
        public Stat damage = new Stat(10);
        public Stat critChance = new Stat(5);    // %
        public Stat critPower = new Stat(150);   // %（150 = 1.5 倍暴击伤害）
        public Stat attackSpeed = new Stat(1);   // 攻速倍率

        [Header("Offense - Elemental")]
        public Stat fireDamage = new Stat();
        public Stat iceDamage = new Stat();
        public Stat lightningDamage = new Stat();

        [Header("Defense")]
        public Stat maxHealth = new Stat(100);
        public Stat healthRegen = new Stat();    // 每秒回复
        public Stat armor = new Stat();          // 护甲
        public Stat evasion = new Stat(5);       // 闪避 %

        [Header("Resistance")]
        public Stat fireResistance = new Stat();      // %
        public Stat iceResistance = new Stat();       // %
        public Stat lightningResistance = new Stat(); // %

        protected virtual void Awake()
        {
            if (defaultStatSetup != null)
                defaultStatSetup.ApplyTo(this);
        }

        // ---------------- 派生值（攻击 / 受击管线只读这些） ----------------

        /// 最大生命：基础最大生命 + 体力反哺（每点体力 +5 生命）
        public float GetMaxHealth() => maxHealth.GetValue() + vitality.GetValue() * 5f;

        /// 每秒生命回复
        public float GetHealthRegen() => healthRegen.GetValue();

        /// 攻速倍率
        public float GetAttackSpeed() => attackSpeed.GetValue();

        // ---- 展示用派生量（§13-C4 UI 属性面板读；与 GetPhysicalDamage 内部口径一致，避免公式漂移）----
        /// 物理基础伤害：基础伤害 + 力量（不含暴击 roll）
        public float GetBaseDamage() => damage.GetValue() + strength.GetValue();
        /// 暴击率 %（敏捷每点 +0.3）
        public float GetCritChance() => critChance.GetValue() + agility.GetValue() * 0.3f;
        /// 暴击伤害 %（150 = 150%，即 1.5 倍）
        public float GetCritPower() => critPower.GetValue();

        /// <summary>
        /// 物理伤害（含力量加成与暴击 roll）。命中端用，受击端再过护甲。
        /// scaleFactor 给普攻/技能各自缩放（§11.8 由 DamageScaleData.physical 提供）。
        /// </summary>
        public float GetPhysicalDamage(out bool isCrit, float scaleFactor = 1f)
        {
            float baseDamage = GetBaseDamage();                 // 力量 → 物理
            float chance = GetCritChance();                     // 敏捷 → 暴击率
            float power = GetCritPower() / 100f;                // 150 → 1.5x

            isCrit = Random.Range(0f, 100f) < chance;
            float final = baseDamage;
            if (isCrit) final *= power;
            return Mathf.Max(final * scaleFactor, 0f);
        }

        /// <summary>
        /// 组装本次攻击的伤害数据包（物理+元素+暴击+主元素+异常状态参数）。
        /// 普攻/技能/投射物共用此入口（§11.8）。
        /// </summary>
        public AttackData GetAttackData(DamageScaleData scale) => new AttackData(this, scale);

        /// <summary>
        /// 元素伤害：取三种元素里数值最高的一种为主元素，另两种各贡献一半，再加智力加成。
        /// 带出主元素类型；三种都≈0 时返回 0/None。scaleFactor 给普攻/技能各自缩放（对齐教程）。
        /// </summary>
        public float GetElementalDamage(out ElementType element, float scaleFactor = 1f)
        {
            float fire = fireDamage.GetValue();
            float ice = iceDamage.GetValue();
            float light = lightningDamage.GetValue();
            float bonus = intelligence.GetValue();        // 智力 → 元素加成（每点 +1）

            float highest = fire;
            element = ElementType.Fire;
            if (ice > highest) { highest = ice; element = ElementType.Ice; }
            if (light > highest) { highest = light; element = ElementType.Lightning; }

            if (highest <= 0f)
            {
                element = ElementType.None;
                return 0f;
            }

            // 非最高的另两种元素各贡献一半（对齐教程）
            float bonusFire = (fire == highest) ? 0f : fire * 0.5f;
            float bonusIce = (ice == highest) ? 0f : ice * 0.5f;
            float bonusLight = (light == highest) ? 0f : light * 0.5f;
            float weaker = bonusFire + bonusIce + bonusLight;

            return (highest + weaker + bonus) * scaleFactor;
        }

        /// 护甲减免比例（0..1），经典递减公式 armor /(armor+100)，上限 85%。受击端用。
        public float GetArmorMitigation()
        {
            float a = Mathf.Max(armor.GetValue(), 0f);
            float mitigation = a / (a + 100f);
            return Mathf.Clamp(mitigation, 0f, 0.85f);
        }

        /// 闪避率（0..1），敏捷反哺，上限 85%。受击端判定是否躲开。
        public float GetEvasion()
        {
            float e = evasion.GetValue() + agility.GetValue() * 0.5f;
            return Mathf.Clamp(e, 0f, 85f) / 100f;
        }

        /// 指定元素的抗性比例（0..1），智力反哺，上限 75%。受击端削减元素伤害（Phase B）。
        public float GetResistance(ElementType element)
        {
            float r = intelligence.GetValue() * 0.5f;
            switch (element)
            {
                case ElementType.Fire: r += fireResistance.GetValue(); break;
                case ElementType.Ice: r += iceResistance.GetValue(); break;
                case ElementType.Lightning: r += lightningResistance.GetValue(); break;
                default: return 0f;
            }
            return Mathf.Clamp(r, 0f, 75f) / 100f;
        }

        /// 按类型寻址裸 Stat（StatModifier / 装备 / buff 用）。
        public Stat GetStatByType(StatType type)
        {
            switch (type)
            {
                case StatType.Strength: return strength;
                case StatType.Agility: return agility;
                case StatType.Intelligence: return intelligence;
                case StatType.Vitality: return vitality;
                case StatType.Damage: return damage;
                case StatType.CritChance: return critChance;
                case StatType.CritPower: return critPower;
                case StatType.AttackSpeed: return attackSpeed;
                case StatType.FireDamage: return fireDamage;
                case StatType.IceDamage: return iceDamage;
                case StatType.LightningDamage: return lightningDamage;
                case StatType.MaxHealth: return maxHealth;
                case StatType.HealthRegen: return healthRegen;
                case StatType.Armor: return armor;
                case StatType.Evasion: return evasion;
                case StatType.FireResistance: return fireResistance;
                case StatType.IceResistance: return iceResistance;
                case StatType.LightningResistance: return lightningResistance;
                default: return null;
            }
        }
    }
}
