using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    public class Entity_Health : MonoBehaviour,IDamagable
    {
        [SerializeField] protected bool isDead;
        [SerializeField] protected float maxHealth = 100;
        protected float health;

        private Entity_VFX entity_VFX;
        private Entity _entity;
        private Slider healthBar; // 子物体上的世界空间血条（uGUI Slider），可为空

        [Header("Death Settings")]
        [SerializeField] private float _destroyDelay = 2f; // 尸体保留时间

        [Header("On Damage Knockback")]
        // 击退效果变量
        [SerializeField] private float _knockbackDuration = .2f;
        [SerializeField] private Vector2 _onDamageKnockback = new Vector2(1.5f, 2.5f);
        [Header("On Heavy Damage Knockback")]
        // 重击效果变量
        [Range(0, 1)]
        [SerializeField] private float _heavyKnockThreshold = .3f;
        [SerializeField] private float _heavyKnockDuration = .5f;
        [SerializeField] private Vector2 _onHeavyDamageKnockback = new Vector2(7f, 7f);

        protected virtual void Awake()
        {
            entity_VFX = GetComponent<Entity_VFX>();
            _entity = GetComponent<Entity>();
            healthBar = GetComponentInChildren<Slider>();
            health = maxHealth;
            UpdateHealthBar();
        }

        public virtual void TakeDamage(float damage,Transform damageDealer)
        {
            if (isDead) return;
            float duration = CalculateDuration(damage);
            Vector2 knockbackDir = CalculateKnockback(damage, damageDealer);
            entity_VFX?.PlayeDamageVFX();


            _entity?.ReciveKnockback(knockbackDir, duration);
            ReduceHealth(damage);
        }

        private Vector2 CalculateKnockback(float damage,Transform damageDealer)
        {


            // --- 计算击退方向 ---
            // 默认向右击退
            Vector2 knockbackDir = IsHeavyDamage(damage)? _onHeavyDamageKnockback: _onDamageKnockback;

            // 如果攻击者在右边，应该向左击退，所以 X 翻转
            if (damageDealer.position.x > transform.position.x)
            {
                knockbackDir.x *= -1;
            }
            // ------------------
            return knockbackDir;
        }

        private float CalculateDuration(float damage)
        {
            return IsHeavyDamage(damage)?_heavyKnockDuration:_knockbackDuration;
        }

        private bool IsHeavyDamage(float damage) => damage / maxHealth >= _heavyKnockThreshold;

        protected virtual void ReduceHealth(float damage)
        {
            health-=damage;
            UpdateHealthBar();
            if (health <= 0) EntityDead();
        }

        // 将当前血量比例同步到血条（无血条时安全跳过）
        private void UpdateHealthBar()
        {
            if (healthBar == null) return;
            healthBar.value = health / maxHealth;
        }

        protected virtual void EntityDead()
        {
            isDead=true;
            _entity.EnterDeath();
            Destroy(gameObject, _destroyDelay);
        }
    }
}
