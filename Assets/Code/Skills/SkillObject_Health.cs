using Game.Core;
using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 时间残影的血量组件：复用 <see cref="Entity_Health"/> 的受击/减伤/记录 lastDamageTaken 管线
    /// （让敌人能像打玩家一样打残影、并记录承伤供精灵治疗结算），但死亡不走实体死亡（残影没有 Entity/
    /// 状态机），改为通知 <see cref="SkillObject_TimeEcho.HandleDeath"/>（化精灵或销毁）。对齐教程 SkillObject_Health。
    /// </summary>
    public class SkillObject_Health : Entity_Health
    {
        // 残影是"诱饵"：被敌人打到第一下（命中、未被闪避）就立即进入消失，不等 HP 耗尽或计时到。
        // 承伤已由 base.TakeDamage 记进 lastDamageTaken，治疗精灵照常按此结算；随后立刻触发死亡
        // （HandleDeath 会放烟雾 VFX + 化精灵/销毁，并 CancelInvoke 掉计时死亡）。
        public override bool TakeDamage(float physicalDamage, float elementalDamage, ElementType element, Transform damageDealer)
        {
            bool landed = base.TakeDamage(physicalDamage, elementalDamage, element, damageDealer);
            if (landed && !isDead)
                EntityDead();
            return landed;
        }

        protected override void EntityDead()
        {
            if (isDead) return;
            isDead = true;
            GetComponent<SkillObject_TimeEcho>()?.HandleDeath();
        }
    }
}
