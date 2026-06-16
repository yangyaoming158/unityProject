using UnityEngine;
using Game.UI;
using Game.Inventory;

namespace Game.Interact
{
    /// <summary>
    /// 可交互 NPC 基类：玩家进入触发器→显示头顶浮动"交互提示"、NPC 图形朝向跟随玩家翻转；玩家离开→收起提示。
    /// 子类（<see cref="Object_Blacksmith"/>/<see cref="Object_Merchant"/>）实现 <c>IInteractable.Interact</c> 打开对应面板。
    /// 对齐教程 Object_NPC，ui 宿主由教程 UI 改为本项目 <see cref="UI_Root"/>。
    /// </summary>
    public class Object_NPC : MonoBehaviour
    {
        protected Transform player;
        protected UI_Root ui;

        [SerializeField] private Transform npc;               // NPC 图形子物体（翻转作用在它上，避免翻到触发器/提示）
        [SerializeField] private GameObject interactToolTip;  // 头顶"按 W 交互"浮动提示
        private bool facingRight = true;

        [Header("Floaty Tooltip")]
        [SerializeField] private float floatSpeed = 8f;
        [SerializeField] private float floatRange = .1f;
        private Vector3 startPosition;

        protected virtual void Awake()
        {
            ui = FindFirstObjectByType<UI_Root>();
            if (interactToolTip != null)
            {
                startPosition = interactToolTip.transform.position;
                interactToolTip.SetActive(false);
            }
        }

        protected virtual void Update()
        {
            HandleNpcFlip();
            HandleToolTipFloat();
        }

        // 提示牌上下正弦浮动
        private void HandleToolTipFloat()
        {
            if (interactToolTip == null || interactToolTip.activeSelf == false) return;
            float yOffset = Mathf.Sin(Time.time * floatSpeed) * floatRange;
            interactToolTip.transform.position = startPosition + new Vector3(0, yOffset);
        }

        // NPC 图形绕 Y 轴翻转始终面向玩家
        private void HandleNpcFlip()
        {
            if (player == null || npc == null) return;

            if (npc.position.x > player.position.x && facingRight)
            {
                npc.Rotate(0, 180, 0);
                facingRight = false;
            }
            else if (npc.position.x < player.position.x && facingRight == false)
            {
                npc.Rotate(0, 180, 0);
                facingRight = true;
            }
        }

        protected virtual void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.GetComponent<Inventory_Base>() == null) return; // 只对玩家（持背包）响应，忽略敌人/投射物
            player = collision.transform;
            if (interactToolTip != null) interactToolTip.SetActive(true);
        }

        protected virtual void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.GetComponent<Inventory_Base>() == null) return;
            player = null;
            if (interactToolTip != null) interactToolTip.SetActive(false);
        }
    }
}
