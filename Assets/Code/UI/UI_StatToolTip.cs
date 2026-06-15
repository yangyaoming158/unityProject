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
            switch (type)
            {
                // 主属性
                case StatType.Strength:
                    return "每点 +1 物理伤害，并 +0.5% 暴击伤害。";
                case StatType.Agility:
                    return "每点 +0.3% 暴击率，并 +0.5% 闪避。";
                case StatType.Intelligence:
                    return "每点 +0.5% 各元素抗性，并为已有的元素伤害 +1 加成（三元素都为 0 时不加成）。";
                case StatType.Vitality:
                    return "每点 +5 最大生命，并 +1 护甲。";

                // 攻击
                case StatType.Damage:
                    return "决定你攻击的物理伤害。";
                case StatType.CritChance:
                    return "攻击触发暴击的几率。";
                case StatType.CritPower:
                    return "暴击时造成的额外伤害倍率。";
                case StatType.AttackSpeed:
                    return "决定你的攻击速度。";

                // 防御
                case StatType.MaxHealth:
                    return "决定你的生命上限。";
                case StatType.HealthRegen:
                    return "每秒恢复的生命值。";
                case StatType.Armor:
                    return "减少受到的物理伤害（上限 85%）。当前减伤："
                         + (playerStats != null ? Mathf.RoundToInt(playerStats.GetArmorMitigation() * 100f) : 0) + "%。";
                case StatType.Evasion:
                    return "完全闪避攻击的几率（上限 85%）。";

                // 元素伤害
                case StatType.FireDamage:
                    return "决定你攻击的火焰伤害。";
                case StatType.IceDamage:
                    return "决定你攻击的冰霜伤害。";
                case StatType.LightningDamage:
                    return "决定你攻击的雷电伤害。";

                // 元素抗性
                case StatType.FireResistance:
                    return "减少受到的火焰伤害。";
                case StatType.IceResistance:
                    return "减少受到的冰霜伤害。";
                case StatType.LightningResistance:
                    return "减少受到的雷电伤害。";

                default:
                    return "暂无该属性的说明。";
            }
        }
    }
}
