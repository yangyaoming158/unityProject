using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    public class Entity_Health : MonoBehaviour,IDamagable
    {
        // §13 唯一装备被动钩子：本实体一次【实际受击】（过完闪避、真扣血）后广播。
        // 寒霜护甲等订阅它在低血量时反制（冰爆）。对齐教程 Entity_Health.OnTakingDamage。
        // （用 System.Action 全限定，避免引 using System 与本文件的 UnityEngine.Random 冲突）
        public event System.Action OnTookDamage;

        [SerializeField] protected bool isDead;
        public bool IsDead => isDead; // 只读：领域展开剔除已死的困住目标时用
        // 无敌开关（默认可受伤）：领域升空失控期间临时置 false，免被白嫖。由 Player_DomainState 进出切换。
        private bool _canTakeDamage = true;
        public void SetCanTakeDamage(bool canTake) => _canTakeDamage = canTake;
        // 上一次实际承受的伤害（过完闪避/护甲/抗性后的最终值）。时间残影化治疗精灵时按此 × 系数回血。
        public float lastDamageTaken { get; protected set; }
        [Tooltip("兜底最大生命：仅当本实体【没有】Entity_Stats 时生效。挂了 Entity_Stats（玩家/敌人）时，" +
                 "最大生命由其 DefaultStatSetupSO 的 maxHealth 决定，改这个字段无效——请去 SO 调。")]
        [SerializeField] protected float maxHealth = 100;
        private const float FallbackMaxHealthDefault = 100f; // 上面 maxHealth 的内联默认；用于"字段被忽略"防呆判断
        protected float health;

        private Entity_VFX entity_VFX;
        private Entity _entity;
        private Entity_Stats _stats; // 受击端属性来源（最大生命 / 闪避 / 护甲 / 抗性），可空
        private Slider healthBar; // 子物体上的世界空间血条（uGUI Slider），可为空

        [Header("Health Regen")]
        [SerializeField] private float _regenInterval = 1f; // 生命回复间隔（秒）
        [SerializeField] private bool _canRegen = true;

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
            _stats = GetComponent<Entity_Stats>();
            healthBar = GetComponentInChildren<Slider>();
            // 最大生命改由属性提供（含体力反哺）；无属性实体才回退到序列化的 maxHealth 字段。
            if (_stats != null)
            {
                // 防呆：有 Entity_Stats 时本字段无效。仅当填了"像是想生效的"正数（>0 且 ≠ 默认 100）才提醒；
                // 0 或默认值是常见的无害残留（如骷髅字段为 0），不刷屏。
                if (maxHealth > 0f && !Mathf.Approximately(maxHealth, FallbackMaxHealthDefault))
                    Debug.LogWarning($"[{name}] Entity_Health.maxHealth({maxHealth}) 被忽略：有 Entity_Stats 时" +
                                     $"最大生命由 DefaultStatSetupSO 决定，请改 SO 的 maxHealth。", this);
                maxHealth = _stats.GetMaxHealth();
            }
            health = maxHealth;
            UpdateHealthBar();

            // 生命回复：按 healthRegen 属性每隔 _regenInterval 回血（healthRegen=0 时为空操作）
            if (_canRegen && _stats != null)
                InvokeRepeating(nameof(RegenerateHealth), _regenInterval, _regenInterval);
        }

        private void RegenerateHealth()
        {
            if (!_canRegen || isDead) return;
            float regen = _stats != null ? _stats.GetHealthRegen() : 0f;
            if (regen > 0f) IncreaseHealth(regen);
        }

        // 回血（钳制到最大生命）。供生命回复与日后药水/治疗调用。
        public void IncreaseHealth(float amount)
        {
            if (isDead) return;
            health = Mathf.Min(health + amount, maxHealth);
            UpdateHealthBar();
        }

        public virtual bool TakeDamage(float physicalDamage, float elementalDamage, ElementType element, Transform damageDealer)
        {
            if (isDead) return false;
            if (!_canTakeDamage) return false; // 无敌（领域升空等）：直接判未命中

            // 闪避判定：躲开则不受伤、不击退、不触发异常状态
            if (_stats != null && Random.value < _stats.GetEvasion())
            {
                // TODO(§15.9)：Miss 飘字 / 闪避表现
                return false;
            }

            // 物理过护甲减免、元素过对应抗性，再合计
            float armorMitigation = _stats != null ? _stats.GetArmorMitigation() : 0f;
            float mitigatedPhysical = physicalDamage * (1f - armorMitigation);

            float resistance = _stats != null ? _stats.GetResistance(element) : 0f;
            float mitigatedElemental = elementalDamage * (1f - resistance);

            float finalDamage = mitigatedPhysical + mitigatedElemental;

            float duration = CalculateDuration(finalDamage);
            Vector2 knockbackDir = CalculateKnockback(finalDamage, damageDealer);
            entity_VFX?.PlayeDamageVFX();
            entity_VFX?.PlayOnHitVfx(damageDealer);


            _entity?.ReciveKnockback(knockbackDir, duration);
            ReduceHealth(finalDamage);
            lastDamageTaken = finalDamage;

            // 受击落地后广播（此时血量已扣，订阅方可据当前血量百分比判定阈值）。唯一装备被动用。
            OnTookDamage?.Invoke();
            return true;
        }

        // 当前血量百分比（0..1）。生命回溯（Shard_TeleportHpRewind）记录/恢复用。
        public float GetHealthPercent() => maxHealth > 0f ? health / maxHealth : 0f;

        // 把血量设为最大生命的指定百分比（钳制）。生命回溯恢复用。
        public void SetHealthToPercent(float percent)
        {
            if (isDead) return;
            health = Mathf.Clamp(maxHealth * percent, 0f, maxHealth);
            UpdateHealthBar();
        }

        // 供异常状态（灼烧/感电）直接扣血：跳过闪避/护甲/击退，纯生命损失
        public void TakeStatusDamage(float damage)
        {
            if (isDead) return;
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
