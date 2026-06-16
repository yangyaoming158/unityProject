using UnityEngine;
using Game.UI; // UI_SkillTree

namespace Game.Inventory
{
    /// <summary>
    /// 消耗品效果：使用后给技能树加技能点（技能之书）。对齐教程 ItemEffect_GrantSkillPoint，
    /// 接本项目 <see cref="UI_SkillTree.AddSkillPoints"/>。技能树运行时默认关闭，故需 Include 非激活对象查找。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item effect/Grant skill point", fileName = "Item effect - Grant skill point")]
    public class ItemEffect_GrantSkillPoint : ItemEffect_DataSO
    {
        [SerializeField] private int pointsToAdd = 1;

        public override void ExecuteEffect()
        {
            var skillTree = Object.FindFirstObjectByType<UI_SkillTree>(FindObjectsInactive.Include);
            if (skillTree != null) skillTree.AddSkillPoints(pointsToAdd);
        }
    }
}
