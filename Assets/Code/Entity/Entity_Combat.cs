using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    public class Entity_Combat : MonoBehaviour
    {
        [Header("TargetDetection")]
        [SerializeField] private Transform _targetCheck;
        [SerializeField] private LayerMask _targetLayer;
        [SerializeField] private float _targetCheckRadius;

        [Tooltip("无 Entity_Stats 时的回退物理伤害（迁移期/无属性实体兜底）")]
        public float damage = 10;

        // 普攻对元素伤害的缩放（对齐教程基础攻击 0.6；技能/装备命中可另传）
        private const float BasicAttackElementalScale = 0.6f;

        private Entity_Stats _stats; // 攻击力改由属性提供（含力量/暴击/元素）

        // 新增：记录上一次攻击的帧数
        private int _lastAttackFrame = -1;

        protected virtual void Awake()
        {
            _stats = GetComponent<Entity_Stats>();
        }

        public void PerformAttack()
        {
            // 1. 【防双击机制】
            // 如果当前帧数 和 上一次攻击帧数 相同，说明这是同一帧内的重复调用
            // 直接退出，不执行攻击
            if (Time.frameCount == _lastAttackFrame)
            {
                return;
            }

            // 更新记录
            _lastAttackFrame = Time.frameCount;

            // --------------------------------------------------
            // 下面是你原本的攻击逻辑
            // --------------------------------------------------

            // 本次攻击的伤害：有属性则走属性（含力量/暴击/元素），否则回退到 damage 字段
            float physicalDamage = damage;
            float elementalDamage = 0f;
            ElementType element = ElementType.None;
            if (_stats != null)
            {
                physicalDamage = _stats.GetPhysicalDamage(out _);
                elementalDamage = _stats.GetElementalDamage(out element, BasicAttackElementalScale);
            }

            var detectedColliders = GetDetectedCollider();
            List<IDamagable> hitTargets = new List<IDamagable>(); // 去重键改为 IDamagable（敌人/玩家的 Entity_Health 与箱子的 Chest 都是 IDamagable）

            foreach (var targetCollider in detectedColliders)
            {
                IDamagable damagable = targetCollider.GetComponent<IDamagable>();

                // 没有可受击接口，或本次攻击帧已处理过同一目标 → 跳过（去重，防多 Collider 重复打击）
                if (damagable == null || hitTargets.Contains(damagable))
                    continue;

                hitTargets.Add(damagable);
                damagable.TakeDamage(physicalDamage, elementalDamage, element, transform);
            }
        }
        public Collider2D[] GetDetectedCollider()
        {
            //在原型区域检测被攻击的对象
            return Physics2D.OverlapCircleAll(_targetCheck.position, _targetCheckRadius, _targetLayer);
        }

        public void OnDrawGizmosSelected()
        {
            if (_targetCheck == null) return;
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(_targetCheck.position, _targetCheckRadius);
        }
    }
}
