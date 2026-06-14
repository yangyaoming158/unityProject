using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 世界中的可拾取物品：配一个 <see cref="ItemDataSO"/>，带 <see cref="Inventory_Base"/> 的实体（玩家）触碰即
    /// 加入背包并销毁自身。OnValidate 在编辑器里自动把精灵设为物品图标并改名，方便摆放。对齐教程 Object_ItemPickup。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Object_ItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemDataSO itemData;
        private Inventory_Item itemToAdd;

        private void Awake()
        {
            if (itemData != null) itemToAdd = new Inventory_Item(itemData);
        }

        private void OnValidate()
        {
            if (itemData == null) return;

            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = itemData.itemIcon;
            gameObject.name = "Object_ItemPickup - " + itemData.itemName;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var inventory = collision.GetComponent<Inventory_Base>();
            if (inventory == null) return;

            bool canAddItem = inventory.CanAddItem() || inventory.FindStackable(itemToAdd) != null;
            if (canAddItem == false) return;

            inventory.AddItem(itemToAdd);
            Destroy(gameObject);
        }
    }
}
