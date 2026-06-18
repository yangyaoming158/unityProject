using UnityEngine;

namespace Game.Inventory
{
    /// <summary>
    /// 世界中的可拾取物品：配一个 <see cref="ItemDataSO"/>，被带 <see cref="Inventory_Base"/> 的实体（玩家）触碰即
    /// 加入背包并销毁自身。两种用法：(1) 场景里手摆的静态拾取物——触发器碰撞体、无刚体，立即可捡；
    /// (2) §14-C5 敌人掉落——经 <see cref="SetupItem"/> 注入数据并给一个散开初速度，作实体下落，落地后转触发器停住再可捡。
    /// 对齐教程 Object_ItemPickup。
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Object_ItemPickup : MonoBehaviour
    {
        [SerializeField] private Vector2 dropForce = new Vector2(3f, 10f); // 掉落散开初速度：x 取 ±dropForce.x，y 向上
        [SerializeField] private ItemDataSO itemData;

        [Space]
        [SerializeField] private SpriteRenderer sr;
        [SerializeField] private Rigidbody2D rb;   // 掉落物用；场景里手摆的静态拾取物可为空
        [SerializeField] private Collider2D col;

        private Inventory_Item itemToAdd;

        private void Awake()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (col == null) col = GetComponent<Collider2D>();
            if (itemData != null) itemToAdd = new Inventory_Item(itemData);
        }

        private void OnValidate()
        {
            if (itemData == null) return;
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            SetupVisuals();
        }

        /// §14-C5 掉落注入：设数据 + 外观，给一个散开初速度向外抛，落地前为实体碰撞（非触发器）。
        public void SetupItem(ItemDataSO itemData)
        {
            this.itemData = itemData;
            itemToAdd = new Inventory_Item(itemData);
            SetupVisuals();

            if (rb != null)
            {
                float xDropForce = Random.Range(-dropForce.x, dropForce.x);
                rb.linearVelocity = new Vector2(xDropForce, dropForce.y);
            }
            if (col != null) col.isTrigger = false;   // 飞行/下落阶段先实体，落地再转触发器
        }

        private void SetupVisuals()
        {
            if (sr != null) sr.sprite = itemData.itemIcon;
            gameObject.name = "Object_ItemPickup - " + itemData.itemName;
        }

        // 掉落物落到地面：转触发器并冻结，停在原地等待拾取（静态拾取物 col 本就是触发器，不会进此分支）。
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (col == null || col.isTrigger) return;
            if (collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                col.isTrigger = true;
                if (rb != null) rb.constraints = RigidbodyConstraints2D.FreezeAll;
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var inventory = collision.GetComponent<Inventory_Base>();
            if (inventory == null) return;

            if (itemToAdd == null && itemData != null) itemToAdd = new Inventory_Item(itemData);
            if (itemToAdd == null) return;

            if (inventory.CanAddItem(itemToAdd) == false) return;

            inventory.AddItem(itemToAdd);
            Destroy(gameObject);
        }
    }
}
