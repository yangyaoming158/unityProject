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

        private void Start() => UpdateAllConnections();

        public bool EnoughSkillPoints(int cost) => skillPoints >= cost;
        public void RemoveSkillPoints(int cost) => skillPoints -= cost;
        public void AddSkillPoints(int points) => skillPoints += points;
        public int SkillPoints => skillPoints;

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
