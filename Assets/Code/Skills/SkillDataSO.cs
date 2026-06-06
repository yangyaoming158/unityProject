using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 技能数据：技能树节点引用它取名字/图标/描述/花费。对齐教程 Skill_DataSO，套用本项目命名空间。
    /// 技能的"实际效果"留到 §11（由 Player_SkillManager 接管；此处 SkillType 占位）。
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

        // TODO §11：public SkillType skillType; —— 解锁时据此定位/启用对应技能
    }
}
