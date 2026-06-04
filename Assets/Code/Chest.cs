using UnityEngine;
using Game.Core;

namespace Game
{
    public class Chest : MonoBehaviour, IDamagable
    {
        private Animator anim;
        private Rigidbody2D rb;
        private Entity_VFX vfx;

        private void Awake()
        {
            anim = GetComponentInChildren<Animator>();
            rb = GetComponent<Rigidbody2D>();
            vfx = GetComponent<Entity_VFX>();
        }

        [Header("open details")]
        [SerializeField] private Vector2 knockback;
        // 箱子无血量：忽略物理/元素伤害数值，仅播放开箱表现与击退；恒返回 true（总会"反应"）
        public bool TakeDamage(float physicalDamage, float elementalDamage, ElementType element, Transform damageDealer)
        {
            if (vfx != null) vfx.PlayeDamageVFX();
            if (anim != null) anim.SetBool(AnimParam.Open, true);
            // --- 修复逻辑开始 ---

            // 1. 计算击退方向：箱子应该向“攻击者反方向”飞
            // 如果攻击者在箱子左边，箱子往右飞；在右边，往左飞
            float direction = 1;
            if (damageDealer != null)
            {
                // 如果攻击者在箱子右侧 (x更大)，方向设为 -1 (向左)
                if (damageDealer.position.x > transform.position.x)
                    direction = -1;
                else
                    direction = 1;
            }

            // 2. 应用速度
            // x 轴根据方向翻转，y 轴保持向上的力
            if (rb != null) rb.linearVelocity = new Vector2(knockback.x * direction, knockback.y);

            // 3. 随机旋转
            // 如果你改用了 Scale 翻转法，这里的旋转就会很正常
            if (rb != null) rb.angularVelocity = Random.Range(-200f, 200f);

            // --- 修复逻辑结束 ---
            return true;
        }
    }
}
