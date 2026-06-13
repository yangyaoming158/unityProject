using UnityEngine;

namespace Game.Skills
{
    /// <summary>
    /// 残影攻击动画的事件桥：攻击动画上的事件调用 AttackTrigger → 残影执行一次范围攻击；
    /// TryTerminate(index) 在最后一次攻击帧触发残影死亡（化精灵/销毁）。挂在残影的动画子物体上。
    /// 方法为 private——Unity 动画事件按名调用即可。对齐教程 SkillObject_AnimationTriggers。
    /// </summary>
    public class SkillObject_AnimationTriggers : MonoBehaviour
    {
        private SkillObject_TimeEcho timeEcho;

        private void Awake()
        {
            timeEcho = GetComponentInParent<SkillObject_TimeEcho>();
        }

        private void AttackTrigger()
        {
            if (timeEcho != null) timeEcho.PerformAttack();
        }

        private void TryTerminate(int currentAttackIndex)
        {
            if (timeEcho != null && currentAttackIndex == timeEcho.maxAttacks)
                timeEcho.HandleDeath();
        }
    }
}
