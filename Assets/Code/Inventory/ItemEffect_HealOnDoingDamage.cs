using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 唯一装备被动：每当玩家普攻命中（造成物理伤害）就按伤害比例回血（吸血）。装备时订阅玩家
    /// <see cref="Game.Core.Entity_Combat.OnDidDamage"/>，卸下退订。对齐教程 ItemEffect_HealOnDoingDamage。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item effect/Heal on doing damage", fileName = "Item effect - Heal on doing damage")]
    public class ItemEffect_HealOnDoingDamage : ItemEffect_DataSO
    {
        [SerializeField, Range(0f, 1f)] private float percentHealedOnAttack = .2f;

        public override void Subscribe(Game.Player.Player player)
        {
            base.Subscribe(player);
            if (player != null && player.Combat != null)
                player.Combat.OnDidDamage += HealOnDoingDamage;
        }

        public override void Unsubscribe()
        {
            if (player != null && player.Combat != null)
                player.Combat.OnDidDamage -= HealOnDoingDamage; // 先退订（需 player），再清引用
            base.Unsubscribe();
            player = null;
        }

        private void HealOnDoingDamage(float physicalDamage)
        {
            if (player != null && player.Health != null)
                player.Health.IncreaseHealth(physicalDamage * percentHealedOnAttack);
        }
    }
}
