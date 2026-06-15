using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Game.Core; // StatType, Entity_Stats

namespace Game.UI
{
    /// <summary>
    /// 角色属性面板的一行：显示某 <see cref="statSlotType"/> 的当前值（装备后实时变）；悬浮弹出该属性说明。
    /// 读玩家 <see cref="Entity_Stats"/> 的派生 getter / 裸 Stat。对齐教程 UI_StatSlot，适配本项目扁平 Entity_Stats。
    /// </summary>
    public class UI_StatSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Entity_Stats playerStats;
        private RectTransform rect;
        private UI_Root ui;

        [SerializeField] private StatType statSlotType;
        [SerializeField] private TextMeshProUGUI statName;
        [SerializeField] private TextMeshProUGUI statValue;

        private void Awake()
        {
            ui = GetComponentInParent<UI_Root>();
            rect = GetComponent<RectTransform>();
            var player = FindFirstObjectByType<Game.Player.Player>();
            playerStats = player != null ? player.Stats : null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (ui != null && ui.statToolTip != null) ui.statToolTip.ShowToolTip(true, rect, statSlotType);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (ui != null && ui.statToolTip != null) ui.statToolTip.ShowToolTip(false, null);
        }

        /// 由 UI_Inventory 在背包/装备变动时调用，刷新本行数值。
        public void UpdateStatValue()
        {
            // 惰性解析：面板首次激活时 UI_Inventory.Awake 可能早于本组件 Awake，这里兜底
            if (playerStats == null)
            {
                var player = FindFirstObjectByType<Game.Player.Player>();
                playerStats = player != null ? player.Stats : null;
            }
            if (playerStats == null || statValue == null) return;

            float value = 0f;
            switch (statSlotType)
            {
                // 主属性（裸 Stat）
                case StatType.Strength:     value = playerStats.strength.GetValue(); break;
                case StatType.Agility:      value = playerStats.agility.GetValue(); break;
                case StatType.Intelligence: value = playerStats.intelligence.GetValue(); break;
                case StatType.Vitality:     value = playerStats.vitality.GetValue(); break;

                // 攻击
                case StatType.Damage:       value = playerStats.GetBaseDamage(); break;
                case StatType.CritChance:   value = playerStats.GetCritChance(); break;
                case StatType.CritPower:    value = playerStats.GetCritPower(); break;
                case StatType.AttackSpeed:  value = playerStats.GetAttackSpeed(); break;

                // 防御
                case StatType.MaxHealth:    value = playerStats.GetMaxHealth(); break;
                case StatType.HealthRegen:  value = playerStats.GetHealthRegen(); break;
                case StatType.Armor:        value = playerStats.armor.GetValue(); break;
                case StatType.Evasion:      value = playerStats.GetEvasion() * 100f; break;

                // 元素伤害（裸 Stat）
                case StatType.FireDamage:      value = playerStats.fireDamage.GetValue(); break;
                case StatType.IceDamage:       value = playerStats.iceDamage.GetValue(); break;
                case StatType.LightningDamage: value = playerStats.lightningDamage.GetValue(); break;

                // 元素抗性（派生，转百分比）
                case StatType.FireResistance:      value = playerStats.GetResistance(ElementType.Fire) * 100f; break;
                case StatType.IceResistance:       value = playerStats.GetResistance(ElementType.Ice) * 100f; break;
                case StatType.LightningResistance: value = playerStats.GetResistance(ElementType.Lightning) * 100f; break;
            }

            int rounded = Mathf.RoundToInt(value);
            statValue.text = IsPercentageStatType(statSlotType) ? rounded + "%" : rounded.ToString();
        }

        private void OnValidate()
        {
            gameObject.name = "UI_StatSlot - " + statSlotType;
            if (statName != null) statName.text = GetStatDisplayName(statSlotType);
        }

        // ---- 共享静态：属性显示名 / 是否百分比（UI_ItemToolTip、UI_StatToolTip 复用，避免重复 switch）----
        public static string GetStatDisplayName(StatType type)
        {
            switch (type)
            {
                case StatType.Strength: return "Strength";
                case StatType.Agility: return "Agility";
                case StatType.Intelligence: return "Intelligence";
                case StatType.Vitality: return "Vitality";
                case StatType.Damage: return "Damage";
                case StatType.CritChance: return "Critical Chance";
                case StatType.CritPower: return "Critical Power";
                case StatType.AttackSpeed: return "Attack Speed";
                case StatType.MaxHealth: return "Max Health";
                case StatType.HealthRegen: return "Health Regeneration";
                case StatType.Armor: return "Armor";
                case StatType.Evasion: return "Evasion";
                case StatType.FireDamage: return "Fire Damage";
                case StatType.IceDamage: return "Ice Damage";
                case StatType.LightningDamage: return "Lightning Damage";
                case StatType.FireResistance: return "Fire Resistance";
                case StatType.IceResistance: return "Ice Resistance";
                case StatType.LightningResistance: return "Lightning Resistance";
                default: return type.ToString();
            }
        }

        public static bool IsPercentageStatType(StatType type)
        {
            switch (type)
            {
                case StatType.CritChance:
                case StatType.CritPower:
                case StatType.Evasion:
                case StatType.FireResistance:
                case StatType.IceResistance:
                case StatType.LightningResistance:
                    return true;
                default:
                    return false;
            }
        }
    }
}
