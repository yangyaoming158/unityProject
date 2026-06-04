using UnityEngine;

namespace Game.Core
{
    public interface IDamagable
    {
        // 伤害拆为物理 + 元素两路：受击端各自过护甲 / 抗性后再合计扣血。
        // element 标识元素类型（用于抗性与异常状态）；damageDealer 用于击退方向与索敌。
        public void TakeDamage(float physicalDamage, float elementalDamage, ElementType element, Transform damageDealer);
    }
}
