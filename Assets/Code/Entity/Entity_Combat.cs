using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    public class Entity_Combat : MonoBehaviour
    {
        // §13 唯一装备被动钩子：每当本实体一次普攻【命中落地】（非闪避）就广播本次物理伤害值。
        // 吸血护符等订阅它按伤害比例回血。对齐教程 Entity_Combat.OnDoingPhysicalDamage。
        // （用 System.Action 全限定，避免引 using System 与本文件的 UnityEngine.Random 冲突）
        public event System.Action<float> OnDidDamage;

        [Header("TargetDetection")]
        [SerializeField] private Transform _targetCheck;
        [SerializeField] private LayerMask _targetLayer;
        [SerializeField] private float _targetCheckRadius;

        [Tooltip("无 Entity_Stats 时的回退物理伤害（迁移期/无属性实体兜底）")]
        public float damage = 10;

        // 普攻对元素伤害的缩放（对齐教程基础攻击 0.6；技能/装备命中可另传）
        private const float BasicAttackElementalScale = 0.6f;

        [Header("Status Effect")]
        [Tooltip("异常状态默认持续时间（秒）")]
        [SerializeField] private float _statusDefaultDuration = 3f;
        [Tooltip("冰冻减速比例（0.5 = 减速一半）")]
        [SerializeField] private float _chillSlowMultiplier = 0.5f;
        [Tooltip("每次感电命中累积的蓄能（满 1 触发链式电击）")]
        [SerializeField] private float _electrifyChargeBuildUp = 0.4f;
        [Tooltip("灼烧总伤 = 火属性伤害 × 此系数")]
        [SerializeField] private float _fireScale = 0.8f;
        [Tooltip("链式电击伤害 = 雷属性伤害 × 此系数")]
        [SerializeField] private float _lightningScale = 2.5f;

        [Header("命中目标特效（在被命中目标处动态爆发 ≥N 个随机偏移）")]
        [Tooltip("命中目标时在其身上生成的打击特效预制体（空=不放；仅玩家赋值=敌人被击中时显示，敌人留空）")]
        [SerializeField] private GameObject _onHitTargetVfx;
        [Tooltip("每次命中生成的特效数量（≥3 个随机偏移营造动态打击感）")]
        [SerializeField] private int _hitVfxCount = 3;
        [Tooltip("随机偏移半径（世界单位）")]
        [SerializeField] private float _hitVfxSpread = 0.6f;
        [Tooltip("逐个出现的间隔秒数（0=同时爆发）")]
        [SerializeField] private float _hitVfxStagger = 0.04f;
        [Tooltip("每个特效的随机缩放区间")]
        [SerializeField] private Vector2 _hitVfxScaleJitter = new Vector2(0.85f, 1.15f);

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

            // 本次普攻的伤害数据包（属性 × 普攻缩放，§11.8 统一路径，与技能/投射物共用）；
            // 无属性实体回退到 damage 字段。
            AttackData attackData = _stats != null ? _stats.GetAttackData(BasicAttackScale()) : null;
            float physicalDamage = attackData != null ? attackData.physicalDamage : damage;
            float elementalDamage = attackData != null ? attackData.elementalDamage : 0f;
            ElementType element = attackData != null ? attackData.element : ElementType.None;

            var detectedColliders = GetDetectedCollider();
            List<IDamagable> hitTargets = new List<IDamagable>(); // 去重键改为 IDamagable（敌人/玩家的 Entity_Health 与箱子的 Chest 都是 IDamagable）

            foreach (var targetCollider in detectedColliders)
            {
                IDamagable damagable = targetCollider.GetComponent<IDamagable>();

                // 没有可受击接口，或本次攻击帧已处理过同一目标 → 跳过（去重，防多 Collider 重复打击）
                if (damagable == null || hitTargets.Contains(damagable))
                    continue;

                hitTargets.Add(damagable);
                bool gotHit = damagable.TakeDamage(physicalDamage, elementalDamage, element, transform);

                // 命中落地 → 广播本次物理伤害，供唯一装备被动（吸血等）订阅（闪避/未命中不触发）
                if (gotHit) OnDidDamage?.Invoke(physicalDamage);

                // 命中且带元素 → 施加对应异常状态（统一走 effectData；闪避/未命中不触发）
                if (gotHit && element != ElementType.None && attackData != null)
                {
                    var handler = targetCollider.GetComponent<Entity_StatusHandler>();
                    if (handler != null) handler.ApplyStatusEffect(element, attackData.effectData);
                }

                // 命中且配了打击特效 → 在目标处爆发一组随机偏移特效（动态打击感；闪避/未命中不触发）
                if (gotHit && _onHitTargetVfx != null)
                    StartCoroutine(SpawnHitBurst(targetCollider.bounds.center));
            }
        }

        // 普攻缩放：把现有调参字段打包成 DamageScaleData（§11.8 与旧管线数值等价）。
        // 技能/装备各自传自己的 DamageScaleData，统一经 Entity_Stats.GetAttackData 取伤害与异常状态参数。
        private DamageScaleData BasicAttackScale() => new DamageScaleData
        {
            physical = 1f,
            elemental = BasicAttackElementalScale,
            chillDuration = _statusDefaultDuration,
            chillSlowMultiplier = _chillSlowMultiplier,
            burnDuration = _statusDefaultDuration,
            burnDamageScale = _fireScale,
            shockDuration = _statusDefaultDuration,
            shockDamageScale = _lightningScale,
            shockCharge = _electrifyChargeBuildUp,
        };

        // 命中目标处爆发 N 个随机偏移/朝向/缩放的一次性打击特效（VFX_SpriteSheetPlayer 播完自毁）。
        private IEnumerator SpawnHitBurst(Vector3 center)
        {
            for (int i = 0; i < _hitVfxCount; i++)
            {
                Vector3 pos = center + (Vector3)(Random.insideUnitCircle * _hitVfxSpread);
                var fx = Instantiate(_onHitTargetVfx, pos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
                float s = Random.Range(_hitVfxScaleJitter.x, _hitVfxScaleJitter.y);
                fx.transform.localScale *= s;
                var sr = fx.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) sr.flipX = Random.value > 0.5f;
                if (_hitVfxStagger > 0f) yield return new WaitForSeconds(_hitVfxStagger);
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
