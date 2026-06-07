using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 技能树管理：技能点记账 + 触发连线刷新 + 一键退还。挂在技能树面板根上。对齐教程 UI_SkillTree。
    /// </summary>
    public class UI_SkillTree : MonoBehaviour
    {
        [SerializeField] private int skillPoints = 10;                 // §10 手填测试用；真实获取（升级/经验）留 §15
        [SerializeField] private UI_TreeConnectHandler[] parentNodes;  // 根节点（连线递归起点）
        [SerializeField] private TextMeshProUGUI pointsText;           // 剩余技能点显示（可空）

        // 玩家技能中枢（§11）：节点解锁/退还时经它定位技能。场景里可空（无玩家时节点解锁仅记账）
        public Game.Player.Player_SkillManager skillManager { get; private set; }

        private void Awake()
        {
            skillManager = FindAnyObjectByType<Game.Player.Player_SkillManager>();
        }

        private void Start()
        {
            UpdateAllConnections();
            RefreshPointsText();
        }

        public bool EnoughSkillPoints(int cost) => skillPoints >= cost;
        public void RemoveSkillPoints(int cost) { skillPoints -= cost; RefreshPointsText(); }
        public void AddSkillPoints(int points) { skillPoints += points; RefreshPointsText(); }
        public int SkillPoints => skillPoints;

        private void RefreshPointsText()
        {
            if (pointsText != null) pointsText.text = $"Skill Points: {skillPoints}";
        }

        [ContextMenu("Reset Skill Tree")]
        public void RefundAllSkills()
        {
            foreach (var node in GetComponentsInChildren<UI_TreeNode>(true))
                node.Refund();
        }

        [ContextMenu("Update All Connections")]
        public void UpdateAllConnections()
        {
            if (parentNodes == null) return;
            foreach (var node in parentNodes)
                if (node != null) node.UpdateAllConnections();
        }
    }
}
