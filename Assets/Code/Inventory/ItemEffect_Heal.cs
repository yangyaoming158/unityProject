using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 消耗品效果：按玩家最大生命的百分比立即回血（喝药）。由背包 TryUseItem → ExecuteEffect 触发。
    /// 消耗品不订阅事件，故 ExecuteEffect 里现取玩家（非缓存 player）。对齐教程 ItemEffect_Heal，
    /// 适配本项目 Game.Player.Player + Entity_Stats.GetMaxHealth + Entity_Health.IncreaseHealth。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item effect/Heal effect", fileName = "Item effect - Heal")]
    public class ItemEffect_Heal : ItemEffect_DataSO
    {
        [SerializeField, Range(0f, 1f)] private float healPercent = .3f;

        public override void ExecuteEffect()
        {
            var p = Object.FindFirstObjectByType<Game.Player.Player>();
            if (p == null || p.Stats == null || p.Health == null) return;

            float healAmount = p.Stats.GetMaxHealth() * healPercent;
            p.Health.IncreaseHealth(healAmount);
        }
    }
}
