using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 中央 UI 宿主（对齐教程 UI，改名 UI_Root 以免 Game.UI.UI 自指）。持技能树与其 ToolTip，
    /// 负责开关技能树面板。日后 §13 背包 / §15 HUD 在此扩展更多 UI 子系统。
    /// </summary>
    public class UI_Root : MonoBehaviour
    {
        public UI_SkillToolTip skillToolTip;
        public UI_SkillTree skillTree;
        private bool skillTreeEnabled;

        [Space]
        public UI_Inventory inventory;   // §13 背包面板（I 键开关）
        public UI_ItemToolTip itemToolTip;   // §13-C4 物品悬浮提示（自隐于屏外，hover 时出现）
        public UI_StatToolTip statToolTip;   // §13-C4 属性悬浮说明
        private bool inventoryEnabled;

        [Space]
        public UI_Storage storageUI;     // §14-C2 仓库面板（铁匠交互打开，离开/ESC 关）
        public UI_Craft craftUI;         // §14-C3 合成面板（与仓库并排，同由铁匠交互开关）
        public UI_Merchant merchantUI;   // §14-C4 商店面板（商人交互打开，离开/ESC 关）

        /// 任意全屏面板（技能树/背包/仓库/合成/商店）打开时为 true。玩家输入采集据此屏蔽"战斗类"操作
        /// （攻击/技能/冲刺/跳跃等），避免点 UI 误触攻击；移动不屏蔽，以便走开关闭 NPC 面板。
        public static bool GameplayInputBlocked { get; private set; }

        private void Awake()
        {
            skillToolTip = GetComponentInChildren<UI_SkillToolTip>(true);
            skillTree = GetComponentInChildren<UI_SkillTree>(true);
            inventory = GetComponentInChildren<UI_Inventory>(true);
            itemToolTip = GetComponentInChildren<UI_ItemToolTip>(true);
            statToolTip = GetComponentInChildren<UI_StatToolTip>(true);
            storageUI = GetComponentInChildren<UI_Storage>(true);
            craftUI = GetComponentInChildren<UI_Craft>(true);
            merchantUI = GetComponentInChildren<UI_Merchant>(true);

            // 运行时默认关闭技能树/背包/仓库/合成/商店（编辑器里保持可见以便搭建）；K/I 键开/关，铁匠/商人界面由 NPC 交互开
            if (skillTree != null) skillTree.gameObject.SetActive(false);
            skillTreeEnabled = false;
            if (inventory != null) inventory.gameObject.SetActive(false);
            inventoryEnabled = false;
            if (storageUI != null) storageUI.gameObject.SetActive(false);
            if (craftUI != null) craftUI.gameObject.SetActive(false);
            if (merchantUI != null) merchantUI.gameObject.SetActive(false);
        }

        private void Update()
        {
            // 旧版 Input（对齐项目输入风格）：K 开关技能树，I 开关背包
            if (Input.GetKeyDown(KeyCode.K))
                ToggleSkillTreeUI();
            else if (Input.GetKeyDown(KeyCode.I))
                ToggleInventoryUI();
            // ESC：关闭任何打开的面板（K/I 开 · ESC 关，更顺手）
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (skillTreeEnabled) SetSkillTreeUI(false);
                if (inventoryEnabled) SetInventoryUI(false);
                if (IsBlacksmithUIOpen()) CloseBlacksmithUI();
                if (merchantUI != null && merchantUI.gameObject.activeSelf) CloseMerchantUI();
            }

            // 每帧重算输入屏蔽标志（自洽：面板被"走开"自动关闭后下一帧即解除屏蔽）
            GameplayInputBlocked = skillTreeEnabled || inventoryEnabled || IsBlacksmithUIOpen()
                || (merchantUI != null && merchantUI.gameObject.activeSelf);
        }

        // 收起所有悬浮提示（切换面板时调用，避免提示卡在主界面）。
        public void SwitchOffAllTooltips()
        {
            if (skillToolTip != null) skillToolTip.ShowToolTip(false, null);
            if (itemToolTip != null) itemToolTip.ShowToolTip(false, null);
            if (statToolTip != null) statToolTip.ShowToolTip(false, null);
        }

        // §14-C2/C3 铁匠界面 = 仓库 + 合成面板并排，由铁匠 NPC 交互/离开整体开关。
        public void OpenBlacksmithUI(Inventory.Inventory_Storage storage)
        {
            if (storageUI != null)
            {
                storageUI.gameObject.SetActive(true);
                storageUI.SetupStorageUI(storage);
            }
            if (craftUI != null)
            {
                craftUI.gameObject.SetActive(true);
                craftUI.SetupCraftUI(storage);
            }
        }

        public void CloseBlacksmithUI()
        {
            if (storageUI != null) storageUI.gameObject.SetActive(false);
            if (craftUI != null) craftUI.gameObject.SetActive(false);
            SwitchOffAllTooltips();
        }

        private bool IsBlacksmithUIOpen()
            => (storageUI != null && storageUI.gameObject.activeSelf)
            || (craftUI != null && craftUI.gameObject.activeSelf);

        // §14-C4 商店面板开/关（由商人 NPC 交互/离开触发）。
        public void OpenMerchantUI(Inventory.Inventory_Merchant merchant, Inventory.Inventory_Player playerInventory)
        {
            if (merchantUI == null) return;
            merchantUI.gameObject.SetActive(true);
            merchantUI.SetupMerchantUI(merchant, playerInventory);
        }

        public void CloseMerchantUI()
        {
            if (merchantUI == null) return;
            merchantUI.gameObject.SetActive(false);
            SwitchOffAllTooltips();
        }

        public void ToggleSkillTreeUI() => SetSkillTreeUI(!skillTreeEnabled);

        private void SetSkillTreeUI(bool enabled)
        {
            skillTreeEnabled = enabled;
            if (skillTree != null) skillTree.gameObject.SetActive(enabled);
            if (skillToolTip != null) skillToolTip.ShowToolTip(false, null);
        }

        public void ToggleInventoryUI() => SetInventoryUI(!inventoryEnabled);

        private void SetInventoryUI(bool enabled)
        {
            inventoryEnabled = enabled;
            if (inventory != null) inventory.gameObject.SetActive(enabled);
            // 关/开背包时强制收起物品/属性提示：避免"鼠标 hover 着不动直接 ESC 关面板 → slot 被禁用收不到
            // OnPointerExit → 提示卡在主界面"。与技能树 SetSkillTreeUI 同样的处理。
            if (itemToolTip != null) itemToolTip.ShowToolTip(false, null);
            if (statToolTip != null) statToolTip.ShowToolTip(false, null);
        }
    }
}
