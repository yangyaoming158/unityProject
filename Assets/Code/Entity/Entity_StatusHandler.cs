using System.Collections;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 实体异常状态驱动：冰冻（减速）/ 灼烧（持续伤害 DoT）/ 感电（蓄能满→链式电击）。
    /// 与 Entity_Health / Entity_Stats / Entity_VFX 平级挂在实体根上。命中方的 Entity_Combat
    /// 在带元素命中时调用本组件施加对应状态。对齐教程 Entity_StatusHandler。
    /// </summary>
    public class Entity_StatusHandler : MonoBehaviour
    {
        private Entity _entity;
        private Entity_Health _health;
        private Entity_Stats _stats;
        private Entity_VFX _vfx;

        private ElementType _currentEffect = ElementType.None;

        [Header("感电（Electrify）")]
        [Tooltip("链式电击特效预制体（可空：留空则只扣血+黄色脉冲）")]
        [SerializeField] private GameObject _lightningStrikeVfx;
        [SerializeField] private float _currentCharge;
        [SerializeField] private float _maximumCharge = 1f;
        private Coroutine _electrifyCo;

        private void Awake()
        {
            _entity = GetComponent<Entity>();
            _health = GetComponent<Entity_Health>();
            _stats = GetComponent<Entity_Stats>();
            _vfx = GetComponent<Entity_VFX>();
        }

        /// <summary>
        /// 能否施加该元素状态：感电可在已感电时继续叠蓄能；其它元素仅在当前无状态时可施加。
        /// </summary>
        public bool CanBeApplied(ElementType element)
        {
            if (element == ElementType.Lightning && _currentEffect == ElementType.Lightning)
                return true;
            return _currentEffect == ElementType.None;
        }

        /// <summary>
        /// 统一入口（§11.8）：按主元素 + 攻击携带的 <see cref="ElementalEffectData"/> 施加对应异常状态。
        /// 技能投射物（SkillObject_Base）与日后迁移后的普攻共用此路径。
        /// </summary>
        public void ApplyStatusEffect(ElementType element, ElementalEffectData effectData)
        {
            if (effectData == null) return;

            if (element == ElementType.Ice && CanBeApplied(ElementType.Ice))
                ApplyChillEffect(effectData.chillDuration, effectData.chillSlowMultiplier);

            if (element == ElementType.Fire && CanBeApplied(ElementType.Fire))
                ApplyBurnEffect(effectData.burnDuration, effectData.totalBurnDamage);

            if (element == ElementType.Lightning && CanBeApplied(ElementType.Lightning))
                ApplyElectrifyEffect(effectData.shockDuration, effectData.shockDamage, effectData.shockCharge);
        }

        // ---------------- 冰冻：减速（时长被冰抗削减） ----------------
        public void ApplyChillEffect(float duration, float slowMultiplier)
        {
            float iceRes = _stats != null ? _stats.GetResistance(ElementType.Ice) : 0f;
            float finalDuration = duration * (1f - iceRes);
            StartCoroutine(ChillCo(finalDuration, slowMultiplier));
        }

        private IEnumerator ChillCo(float duration, float slowMultiplier)
        {
            _currentEffect = ElementType.Ice;
            _entity?.SlowDownEntity(duration, slowMultiplier);
            _vfx?.PlayOnStatusVfx(duration, ElementType.Ice);

            yield return new WaitForSeconds(duration);
            _currentEffect = ElementType.None;
        }

        // ---------------- 灼烧：持续伤害（总伤被火抗削减） ----------------
        public void ApplyBurnEffect(float duration, float fireDamage)
        {
            float fireRes = _stats != null ? _stats.GetResistance(ElementType.Fire) : 0f;
            float finalDamage = fireDamage * (1f - fireRes);
            StartCoroutine(BurnCo(duration, finalDamage));
        }

        private IEnumerator BurnCo(float duration, float totalDamage)
        {
            _currentEffect = ElementType.Fire;
            _vfx?.PlayOnStatusVfx(duration, ElementType.Fire);

            const int ticksPerSecond = 2;
            int tickCount = Mathf.Max(1, Mathf.RoundToInt(ticksPerSecond * duration));
            float damagePerTick = totalDamage / tickCount;
            float interval = 1f / ticksPerSecond;

            for (int i = 0; i < tickCount; i++)
            {
                _health?.TakeStatusDamage(damagePerTick);
                yield return new WaitForSeconds(interval);
            }

            _currentEffect = ElementType.None;
        }

        // ---------------- 感电：蓄能，满则链式电击（蓄能被雷抗削减） ----------------
        public void ApplyElectrifyEffect(float duration, float damage, float charge)
        {
            float lightRes = _stats != null ? _stats.GetResistance(ElementType.Lightning) : 0f;
            float finalCharge = charge * (1f - lightRes);
            _currentCharge += finalCharge;

            if (_currentCharge >= _maximumCharge)
            {
                DoLightningStrike(damage);
                StopElectrify();
                return;
            }

            if (_electrifyCo != null) StopCoroutine(_electrifyCo);
            _electrifyCo = StartCoroutine(ElectrifyCo(duration));
        }

        private IEnumerator ElectrifyCo(float duration)
        {
            _currentEffect = ElementType.Lightning;
            _vfx?.PlayOnStatusVfx(duration, ElementType.Lightning);

            yield return new WaitForSeconds(duration);
            StopElectrify();
        }

        private void DoLightningStrike(float damage)
        {
            if (_lightningStrikeVfx != null)
            {
                var fx = Instantiate(_lightningStrikeVfx, transform.position, Quaternion.identity);
                FitLightningToTarget(fx);
            }
            _health?.TakeStatusDamage(damage);
        }

        /// <summary>
        /// 让落雷特效适配被电实体：按其身高缩放到约 1.15×，并通过 <see cref="VFX_FollowTarget"/>
        /// 每帧居中跟随。锚点用本实体的 <see cref="Collider2D"/>（在根上、不随动画姿态/翻转抖动、随实体移动），
        /// 而非动画 SpriteRenderer 的包围盒——后者会因每次落雷快照到不同动画帧而落点忽左忽右（不稳定居中）。
        /// </summary>
        private void FitLightningToTarget(GameObject fx)
        {
            var fxSr = fx.GetComponentInChildren<SpriteRenderer>();
            if (fxSr == null || fxSr.sprite == null) return; // 取不到则保持原样，不报错

            // 稳定锚点：碰撞体包围盒（不随动画姿态抖动），无则回退到自身位置 2×2 盒
            var anchor = GetComponent<Collider2D>();
            Bounds b = anchor != null ? anchor.bounds : new Bounds(transform.position, Vector3.one * 2f);

            // 缩放：雷单帧原生高度（scale=1，世界单位）→ 目标身高 × 1.15
            float fxNativeHeight = fxSr.sprite.bounds.size.y;
            float scale = fxNativeHeight > 0f ? (b.size.y * 1.15f) / fxNativeHeight : 1f;
            fx.transform.localScale = new Vector3(scale, scale, 1f);

            // 轴心无关地居中：sprite.bounds.center 是几何中心相对原点的偏移；跟随组件每帧用它把
            // 雷柱视觉中心对到碰撞体中心（该图集轴心其实是 Center，绝不能再按左下角左移/下移）
            Vector2 visualOffset = (Vector2)fxSr.sprite.bounds.center * scale;
            fx.AddComponent<VFX_FollowTarget>().Init(transform, anchor, visualOffset);
        }

        private void StopElectrify()
        {
            _currentEffect = ElementType.None;
            _currentCharge = 0f;
            _vfx?.StopAllVfx();
        }

        /// <summary>
        /// 清除全部负面异常状态（时间残影净化精灵 <see cref="Game.Skills.SkillUpgradeType.TimeEcho_CleanseWisp"/> 用）：
        /// 停掉灼烧/感电的 DoT 协程、解除冰冻减速、清空感电蓄能与状态 VFX，重置为无状态。
        /// </summary>
        public void RemoveAllNegativeEffects()
        {
            StopAllCoroutines();        // 停 ChillCo/BurnCo/ElectrifyCo（本组件只跑状态协程）
            _entity?.StopSlowDown();    // 冰冻减速立即还原（减速协程在 Entity 上，不在本组件）
            _currentEffect = ElementType.None;
            _currentCharge = 0f;
            _vfx?.StopAllVfx();
        }
    }
}
