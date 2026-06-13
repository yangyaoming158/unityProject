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
        // 同一次冲刺内，起步若获准生成附带效果，落点(AndArrival 档)复用此标记，不再二次过冷却——
        // 否则起步刚 SetSkillOnCooldown 会把同一次冲刺的落点残影/碎片误挡掉。
        private bool _effectArmedThisDash;

        public void OnStartEffect()
        {
            bool wantsClone = Unlocked(SkillUpgradeType.Dash_CloneOnStart) || Unlocked(SkillUpgradeType.Dash_CloneOnStartAndArrival);
            bool wantsShard = Unlocked(SkillUpgradeType.Dash_ShardOnStart) || Unlocked(SkillUpgradeType.Dash_ShardOnStartAndArrival);

            // 冲刺附带效果（残影/碎片）走 Dash 技能自己的冷却，避免狂冲无限刷屏（基础冲刺仍是无冷却的核心移动，
            // 这里只节流"附带生成"）。直接查 OnCooldown 而不走 CanUseSkill，免得冷却中每次冲刺都打一行日志。
            _effectArmedThisDash = (wantsClone || wantsShard) && OnCooldown() == false;
            if (_effectArmedThisDash == false) return;

            if (wantsClone) CreateClone();
            if (wantsShard) CreateShard();

            SetSkillOnCooldown();
        }

        public void OnEndEffect()
        {
            if (_effectArmedThisDash == false) return; // 起步就被冷却挡下的冲刺，落点也不补生成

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
            // §12：经 Player_SkillManager 在玩家处生成一个时间残影（不经 TimeEcho 的施放冷却）
            if (skillManager != null && skillManager.timeEcho != null)
                skillManager.timeEcho.CreateTimeEcho();
        }
    }
}
