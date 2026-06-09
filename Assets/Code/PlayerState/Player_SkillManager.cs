using UnityEngine;
using Game.Skills;

namespace Game.Player
{
    /// <summary>
    /// 玩家技能中枢：持有各具体技能实例（挂在本组件下的子物体上），并按 <see cref="SkillType"/>
    /// 寻址技能（供技能树解锁/退还时定位）。挂在 Player 预制体根上。对齐教程 Player_SkillManager。
    /// </summary>
    public class Player_SkillManager : MonoBehaviour
    {
        public Skill_Dash dash { get; private set; }
        public Skill_Shard shard { get; private set; }
        public Skill_SwordThrow swordThrow { get; private set; }   // §12 投剑

        private void Awake()
        {
            dash = GetComponentInChildren<Skill_Dash>();
            shard = GetComponentInChildren<Skill_Shard>();
            swordThrow = GetComponentInChildren<Skill_SwordThrow>();
        }

        public Skill_Base GetSkillByType(SkillType type)
        {
            switch (type)
            {
                case SkillType.Dash: return dash;
                case SkillType.TimeShard: return shard;
                case SkillType.SwordThrow: return swordThrow;

                default:
                    Debug.Log($"Skill type {type} 尚未实现（§12）");
                    return null;
            }
        }
    }
}
