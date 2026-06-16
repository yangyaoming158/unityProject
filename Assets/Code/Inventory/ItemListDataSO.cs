using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 一组物品数据的容器（ScriptableObject）：商人进货池（§14-C4）与敌人掉落表（§14-C5）共用同一种结构。
    /// 对齐教程 ItemListDataSO。资产放 Assets/Data/Items/。
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Setup/Item Data/Item list", fileName = "List of items - ")]
    public class ItemListDataSO : ScriptableObject
    {
        public ItemDataSO[] itemList;
    }
}
