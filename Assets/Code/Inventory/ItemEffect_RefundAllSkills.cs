using UnityEngine;
using Game.UI; // UI_SkillTree

namespace Game.Inventory
{
    /// <summary>
    /// 消耗品效果：使用后退还全部已解锁技能、返还技能点（重修卷轴）。对齐教程 ItemEffect_RefundAllSkills，
    /// 接本项目 <see cref="UI_SkillTree.RefundAllSkills"/>。技能树运行时默认关闭，故需 Include 非激活对象查找。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item effect/Refund all skills", fileName = "Item effect - Refund all skills")]
    public class ItemEffect_RefundAllSkills : ItemEffect_DataSO
    {
        public override void ExecuteEffect()
        {
            var skillTree = Object.FindFirstObjectByType<UI_SkillTree>(FindObjectsInactive.Include);
            if (skillTree != null) skillTree.RefundAllSkills();
        }
    }
}
