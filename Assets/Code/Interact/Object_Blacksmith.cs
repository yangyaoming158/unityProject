using UnityEngine;
using Game.Core;
using Game.Inventory;

namespace Game.Interact
{
    /// <summary>
    /// 铁匠 NPC：玩家交互打开仓库（§14-C2）+ 合成（§14-C3）面板。仓库组件 <see cref="Inventory_Storage"/> 挂在本物体上，
    /// 交互时把玩家背包注入仓库再开面板；玩家离开触发器自动关面板。对齐教程 Object_Blacksmith。
    /// </summary>
    public class Object_Blacksmith : Object_NPC, IInteractable
    {
        private const string IsBlacksmithParam = "isBlacksmith"; // NPC.controller 的 bool 参数（true→打铁 idle，false→商人 idle）
        private Animator anim;
        private Inventory_Storage storage;

        protected override void Awake()
        {
            base.Awake();
            anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool(IsBlacksmithParam, true); // 同一 NPC.controller，铁匠切到打铁动画
            storage = GetComponent<Inventory_Storage>();
        }

        public void Interact()
        {
            if (ui == null || storage == null) return;

            // 把当前玩家的背包注入仓库（玩家进触发器时 player 已被 Object_NPC 记录），再开仓库面板
            Inventory_Player playerInventory = player != null ? player.GetComponent<Inventory_Player>() : null;
            if (playerInventory != null) storage.SetInventory(playerInventory);

            ui.OpenStorageUI(storage); // §14-C3 再叠加合成面板
        }

        protected override void OnTriggerExit2D(Collider2D collision)
        {
            base.OnTriggerExit2D(collision);
            if (collision.GetComponent<Inventory_Base>() == null) return; // 只对玩家离开收面板
            if (ui != null) ui.CloseStorageUI();
        }
    }
}
