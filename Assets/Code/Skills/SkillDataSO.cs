using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 技能数据：技能树节点引用它取名字/图标/描述/花费 + 解锁信息。对齐教程 Skill_DataSO，套用本项目命名空间。
    /// §11 起：节点解锁时据 <see cref="skillType"/> 定位技能、用 <see cref="upgradeData"/> 切换其升级档。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Skill Data", fileName = "Skill data - ")]
    public class SkillDataSO : ScriptableObject
    {
        public int cost = 1;

        [Header("Skill description")]
        public string displayName;
        [TextArea]
        public string description;
        public Sprite icon;

        [Header("Unlock & Upgrade")]
        public bool unlockedByDefault;          // 开局即解锁（如基础冲刺；建议 cost=0 不扣点）
        public SkillType skillType;             // 解锁时定位到哪个技能
        public UpgradeData upgradeData;         // 解锁时写给该技能的升级档/冷却/伤害缩放
    }
}
