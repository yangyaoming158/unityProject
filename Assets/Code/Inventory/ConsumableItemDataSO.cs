using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 消耗品数据：药水 / 卷轴等。使用时由背包 <see cref="Inventory_Base.TryUseItem"/> 触发其
    /// <see cref="ItemDataSO.itemEffect"/> 的 ExecuteEffect，并减一层堆叠。对齐教程 ConsumableItemDataSO。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Consumable item", fileName = "Consumable data - ")]
    public class ConsumableItemDataSO : ItemDataSO
    {
    }
}
