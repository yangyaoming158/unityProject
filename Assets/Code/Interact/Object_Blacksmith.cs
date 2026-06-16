using UnityEngine;
using Game.Core;

namespace Game.Interact
{
    /// <summary>
    /// 铁匠 NPC：玩家交互打开仓库 + 合成面板。仓库逻辑/UI 在 §14-C2、合成在 §14-C3 接入；此处 C1 先占位（只记日志）。
    /// 对齐教程 Object_Blacksmith（教程里 Interact 调 ui.storageUI/craftUI.Setup… 并 SetActive）。
    /// </summary>
    public class Object_Blacksmith : Object_NPC, IInteractable
    {
        private const string IsBlacksmithParam = "isBlacksmith"; // NPC.controller 的 bool 参数（true→打铁 idle，false→商人 idle）
        private Animator anim;

        protected override void Awake()
        {
            base.Awake();
            anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetBool(IsBlacksmithParam, true); // 同一 NPC.controller，铁匠切到打铁动画
        }

        public void Interact()
        {
            // §14-C2/C3：打开仓库 + 合成面板（ui.storageUI.SetupStorageUI / ui.craftUI.SetupCraftUI）。当前为占位。
            Debug.Log("[§14] 与铁匠交互 —— 仓库/合成面板留 C2/C3");
        }
    }
}
