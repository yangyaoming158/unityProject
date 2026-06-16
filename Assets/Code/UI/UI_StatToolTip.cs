using TMPro;
using UnityEngine;
using Game.Core; // StatType, Entity_Stats

namespace Game.UI
{
    /// <summary>
    /// 属性悬浮说明：解释某 <see cref="StatType"/> 的作用（含护甲当前减伤等动态文本）。
    /// 对齐教程 UI_StatToolTip，适配本项目 Entity_Stats（GetArmorMitigation 无参）。
    /// </summary>
    public class UI_StatToolTip : UI_ToolTip
    {
        private Entity_Stats playerStats;
        private TextMeshProUGUI statToolTipText;

        protected override void Awake()
        {
            base.Awake();
            var player = FindFirstObjectByType<Game.Player.Player>();
            playerStats = player != null ? player.Stats : null;
            statToolTipText = GetComponentInChildren<TextMeshProUGUI>();
        }

        public void ShowToolTip(bool show, RectTransform targetRect, StatType statType)
        {
            base.ShowToolTip(show, targetRect);
            if (!show || statToolTipText == null) return;
            statToolTipText.text = GetStatTextByType(statType);
        }

        private string GetStatTextByType(StatType type)
        {
            // 游戏内 UI 统一英文（与技能/属性/物品名一致；工程 TMP 字体 LiberationSans 无中文字形）。注释保持中文。
            switch (type)
            {
                // 主属性
                case StatType.Strength:
                    return "Each point: +1 physical damage and +0.5% critical power.";
                case StatType.Agility:
                    return "Each point: +0.3% critical chance and +0.5% evasion.";
                case StatType.Intelligence:
                    return "Each point: +0.5% to all elemental resistances, and +1 to each elemental damage you already have.";
                case StatType.Vitality:
                    return "Each point: +5 max health and +1 armor.";

                // 攻击
                case StatType.Damage:
                    return "Determines the physical damage of your attacks.";
                case StatType.CritChance:
                    return "Chance for your attacks to land a critical hit.";
                case StatType.CritPower:
                    return "Bonus damage multiplier on critical hits.";
                case StatType.AttackSpeed:
                    return "Determines your attack speed.";

                // 防御
                case StatType.MaxHealth:
                    return "Determines your maximum health.";
                case StatType.HealthRegen:
                    return "Health restored per second.";
                case StatType.Armor:
                    return "Reduces incoming physical damage (cap 85%). Current mitigation: "
                         + (playerStats != null ? Mathf.RoundToInt(playerStats.GetArmorMitigation() * 100f) : 0) + "%.";
                case StatType.Evasion:
                    return "Chance to fully dodge an attack (cap 85%).";

                // 元素伤害
                case StatType.FireDamage:
                    return "Determines the fire damage of your attacks.";
                case StatType.IceDamage:
                    return "Determines the ice damage of your attacks.";
                case StatType.LightningDamage:
                    return "Determines the lightning damage of your attacks.";

                // 元素抗性
                case StatType.FireResistance:
                    return "Reduces incoming fire damage.";
                case StatType.IceResistance:
                    return "Reduces incoming ice damage.";
                case StatType.LightningResistance:
                    return "Reduces incoming lightning damage.";

                default:
                    return "No description available.";
            }
        }
    }
}
