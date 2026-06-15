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
        private bool inventoryEnabled;

        private void Awake()
        {
            skillToolTip = GetComponentInChildren<UI_SkillToolTip>(true);
            skillTree = GetComponentInChildren<UI_SkillTree>(true);
            inventory = GetComponentInChildren<UI_Inventory>(true);

            // 运行时默认关闭技能树/背包（编辑器里保持可见以便搭建）；之后 K/I 键开/关
            if (skillTree != null) skillTree.gameObject.SetActive(false);
            skillTreeEnabled = false;
            if (inventory != null) inventory.gameObject.SetActive(false);
            inventoryEnabled = false;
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
            }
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
        }
    }
}
