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

        public float damage = 10;

        // 新增：记录上一次攻击的帧数
        private int _lastAttackFrame = -1;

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

            var detectedColliders = GetDetectedCollider();
            List<Entity_Health> hitTargets = new List<Entity_Health>(); // 之前的去重逻辑也要保留

            foreach (var targetCollider in detectedColliders)
            {
                IDamagable damagable = targetCollider.GetComponent<IDamagable>();
                Entity_Health targetHP = targetCollider.GetComponent<Entity_Health>();

                // 结合之前的 List 去重，防止多 Collider 问题
                // 2.关键判定：
                // A. 对方必须有血条 (targetHP != null)
                // B. 对方必须没有在这个攻击帧被处理过 (!hitTargets.Contains(targetHP))
                // C. 对方必须有继承可攻击的接口
                if (damagable != null && targetHP != null && !hitTargets.Contains(targetHP))
                {
                    hitTargets.Add(targetHP);// 3. 将这个敌人加入“已打击”名单
                    damagable.TakeDamage(damage, transform);
                }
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
