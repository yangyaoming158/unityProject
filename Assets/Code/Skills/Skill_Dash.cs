using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 冲刺技能：不 gate 基础冲刺（那是核心移动 PlayerController/Player_DashState 的事），
    /// 只在冲刺起步/落点按已解锁的升级档附带生成 残影（§12）/碎片（§11）。
    /// 由 <see cref="Game.Player.Player_DashState"/> 的 Enter/Exit 调用。对齐教程 Skill_Dash。
    /// </summary>
    public class Skill_Dash : Skill_Base
    {
        public void OnStartEffect()
        {
            if (Unlocked(SkillUpgradeType.Dash_CloneOnStart) || Unlocked(SkillUpgradeType.Dash_CloneOnStartAndArrival))
                CreateClone();

            if (Unlocked(SkillUpgradeType.Dash_ShardOnStart) || Unlocked(SkillUpgradeType.Dash_ShardOnStartAndArrival))
                CreateShard();
        }

        public void OnEndEffect()
        {
            if (Unlocked(SkillUpgradeType.Dash_CloneOnStartAndArrival))
                CreateClone();

            if (Unlocked(SkillUpgradeType.Dash_ShardOnStartAndArrival))
                CreateShard();
        }

        private void CreateShard()
        {
            if (skillManager != null && skillManager.shard != null)
                skillManager.shard.CreateRawShard();
        }

        private void CreateClone()
        {
            // TODO §12：经 Player_SkillManager 生成 Time Echo 残影
            Debug.Log("Create time echo clone!（§12 实装）");
        }
    }
}
