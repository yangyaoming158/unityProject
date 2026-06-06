using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 技能悬浮提示：显示名字/描述/需求；需求按"满足绿·未满足红·重要色"着色；被锁定技能点击时闪烁提示。
    /// 对齐教程 UI_SkillToolTip。依赖 TextMeshPro。
    /// </summary>
    public class UI_SkillToolTip : UI_ToolTip
    {
        private UI_Root ui;
        private UI_SkillTree skillTree;

        [SerializeField] private TextMeshProUGUI skillName;
        [SerializeField] private TextMeshProUGUI skillDescription;
        [SerializeField] private TextMeshProUGUI skillRequirements;

        [Space]
        [SerializeField] private string metConditionHex = "#42FF4F";
        [SerializeField] private string notMetConditionHex = "#FF4242";
        [SerializeField] private string importantInfoHex = "#FFD500";
        [SerializeField] private string lockedSkillText = "You've taken a different path - this skill is now locked.";

        private Coroutine textEffectCo;

        protected override void Awake()
        {
            base.Awake();
            ui = GetComponentInParent<UI_Root>();
            skillTree = ui != null ? ui.GetComponentInChildren<UI_SkillTree>(true) : null;
        }

        public void ShowToolTip(bool show, RectTransform targetRect, UI_TreeNode node)
        {
            base.ShowToolTip(show, targetRect);
            if (!show || node == null || node.skillData == null) return;

            skillName.text = node.skillData.displayName;
            skillDescription.text = node.skillData.description;

            string lockedText = GetColoredText(importantInfoHex, lockedSkillText);
            skillRequirements.text = node.isLocked
                ? lockedText
                : GetRequirements(node.skillData.cost, node.neededNodes, node.conflictNodes);
        }

        public void LockedSkillEffect()
        {
            if (textEffectCo != null) StopCoroutine(textEffectCo);
            textEffectCo = StartCoroutine(TextBlinkEffectCo(skillRequirements, .15f, 3));
        }

        private IEnumerator TextBlinkEffectCo(TextMeshProUGUI text, float interval, int count)
        {
            for (int i = 0; i < count; i++)
            {
                text.text = GetColoredText(notMetConditionHex, lockedSkillText);
                yield return new WaitForSeconds(interval);
                text.text = GetColoredText(importantInfoHex, lockedSkillText);
                yield return new WaitForSeconds(interval);
            }
        }

        private string GetRequirements(int cost, UI_TreeNode[] neededNodes, UI_TreeNode[] conflictNodes)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Requirements:");

            string costColor = skillTree != null && skillTree.EnoughSkillPoints(cost) ? metConditionHex : notMetConditionHex;
            sb.AppendLine(GetColoredText(costColor, $"- {cost} skill point(s)"));

            foreach (var node in neededNodes)
            {
                if (node == null || node.skillData == null) continue;
                string nodeColor = node.isUnlocked ? metConditionHex : notMetConditionHex;
                sb.AppendLine(GetColoredText(nodeColor, $"- {node.skillData.displayName}"));
            }

            if (conflictNodes.Length <= 0) return sb.ToString();

            sb.AppendLine();
            sb.AppendLine(GetColoredText(importantInfoHex, "Locks out: "));
            foreach (var node in conflictNodes)
            {
                if (node == null || node.skillData == null) continue;
                sb.AppendLine(GetColoredText(importantInfoHex, $"- {node.skillData.displayName}"));
            }
            return sb.ToString();
        }
    }
}
