using Game.Core;

namespace Game.Skills
{
    /// <summary>
    /// 时间残影的血量组件：复用 <see cref="Entity_Health"/> 的受击/减伤/记录 lastDamageTaken 管线
    /// （让敌人能像打玩家一样打残影、并记录承伤供精灵治疗结算），但死亡不走实体死亡（残影没有 Entity/
    /// 状态机），改为通知 <see cref="SkillObject_TimeEcho.HandleDeath"/>（化精灵或销毁）。对齐教程 SkillObject_Health。
    /// </summary>
    public class SkillObject_Health : Entity_Health
    {
        protected override void EntityDead()
        {
            if (isDead) return;
            isDead = true;
            GetComponent<SkillObject_TimeEcho>()?.HandleDeath();
        }
    }
}
