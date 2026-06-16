using UnityEngine;
using Game.Core; // IDamagable, Entity_StatusHandler, ElementType, DamageScaleData, ElementalEffectData

namespace Game.Inventory
{
    /// <summary>
    /// 唯一装备被动：当玩家受击且血量跌破阈值（带冷却）时，向四周敌人爆发一圈冰伤 + 冰冻减速（反制）。
    /// 装备时订阅玩家 <see cref="Entity_Health.OnTookDamage"/>，卸下退订。对齐教程 ItemEffect_IceBlastOnTakingDamage，
    /// 适配本项目伤害管线（IDamagable.TakeDamage + Entity_StatusHandler.ApplyStatusEffect）。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item effect/Ice blast on taking damage", fileName = "Item effect - Ice blast")]
    public class ItemEffect_IceBlastOnTakingDamage : ItemEffect_DataSO
    {
        [Header("Blast")]
        [SerializeField] private float iceDamage = 25f;
        [SerializeField] private LayerMask whatIsEnemy;
        [SerializeField] private float radius = 1.8f;

        [Space]
        [SerializeField, Range(0f, 1f)] private float healthPercentTrigger = .25f; // 低于此血量比例才触发
        [SerializeField] private float cooldown = 8f;
        private float lastTimeUsed = -999f;

        [Header("Chill on blast")]
        [SerializeField] private float chillDuration = 3f;
        [SerializeField, Range(0f, 1f)] private float chillSlowMultiplier = .5f;

        [Header("Optional VFX (留空=不放)")]
        [SerializeField] private GameObject iceBlastVfx;
        [SerializeField] private GameObject onHitVfx;

        public override void Subscribe(Game.Player.Player player)
        {
            base.Subscribe(player);
            if (player != null && player.Health != null)
                player.Health.OnTookDamage += ExecuteEffect;
        }

        public override void Unsubscribe()
        {
            if (player != null && player.Health != null)
                player.Health.OnTookDamage -= ExecuteEffect;
            base.Unsubscribe();
            player = null;
        }

        public override void ExecuteEffect()
        {
            if (player == null || player.Health == null) return;

            bool noCooldown = Time.time >= lastTimeUsed + cooldown;
            bool reachedThreshold = player.Health.GetHealthPercent() <= healthPercentTrigger;
            if (!noCooldown || !reachedThreshold) return;

            lastTimeUsed = Time.time;
            if (iceBlastVfx != null)
                Object.Instantiate(iceBlastVfx, player.transform.position, Quaternion.identity);

            DamageEnemiesWithIce();
        }

        private void DamageEnemiesWithIce()
        {
            // 冰冻参数从玩家属性 × 缩放算出（与普攻/技能同一套 ElementalEffectData 口径）
            var effectData = new ElementalEffectData(player.Stats, new DamageScaleData
            {
                chillDuration = chillDuration,
                chillSlowMultiplier = chillSlowMultiplier,
            });

            Collider2D[] enemies = Physics2D.OverlapCircleAll(player.transform.position, radius, whatIsEnemy);
            foreach (var target in enemies)
            {
                // 箱子与敌人共层，但只反制带 Enemy 组件的真敌人（项目统一约定，见 CLAUDE.md）
                if (target.GetComponent<Game.Enemy.Enemy>() == null) continue;

                IDamagable damagable = target.GetComponent<IDamagable>();
                if (damagable == null) continue;

                bool gotHit = damagable.TakeDamage(0f, iceDamage, ElementType.Ice, player.transform);
                if (!gotHit) continue; // 闪避/未命中：不挂冰冻、不放特效

                var handler = target.GetComponent<Entity_StatusHandler>();
                if (handler != null) handler.ApplyStatusEffect(ElementType.Ice, effectData);

                if (onHitVfx != null)
                    Object.Instantiate(onHitVfx, target.transform.position, Quaternion.identity);
            }
        }
    }
}
