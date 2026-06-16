using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Skills;

namespace Game.UI
{
    /// <summary>
    /// 技能树节点：图标 + 解锁状态（未解锁/已解锁/被锁死）+ 悬浮提示 + 点击解锁。对齐教程 UI_TreeNode。
    /// 解锁/退还会改技能点与连线颜色；实际技能效果留 §11（见 Unlock/Refund 内 TODO）。
    /// </summary>
    public class UI_TreeNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        private UI_Root ui;
        private RectTransform rect;
        private UI_SkillTree skillTree;
        private UI_TreeConnectHandler connectHandler;

        [Header("Unlock details")]
        public UI_TreeNode[] neededNodes;     // 需先解锁的前置
        public UI_TreeNode[] conflictNodes;   // 解锁本节点会锁死的互斥节点
        public bool isUnlocked;
        public bool isLocked;

        [Header("Skill details")]
        public SkillDataSO skillData;
        [SerializeField] private string skillName;
        [SerializeField] private Image skillIcon;
        [SerializeField] private int skillCost;
        [SerializeField] private string lockedColorHex = "#9F9797";
        private Color lastColor;

        private void Awake()
        {
            ui = GetComponentInParent<UI_Root>();
            rect = GetComponent<RectTransform>();
            skillTree = GetComponentInParent<UI_SkillTree>();
            connectHandler = GetComponent<UI_TreeConnectHandler>();

            UpdateIconColor(GetColorByHex(lockedColorHex));
        }

        private void Start()
        {
            // 开局默认解锁（如基础冲刺；建议这类节点 cost=0 以免扣点）
            if (skillData != null && skillData.unlockedByDefault && !isUnlocked)
                Unlock();
        }

        public void Refund()
        {
            // 只对【实际解锁过（已付费）】的节点退点：否则 RefundAllSkills 对全树每个节点都退 cost，
            // 会把大量从未解锁节点的 cost 也加回来，导致技能点膨胀（10→22 bug）。
            bool wasUnlocked = isUnlocked;

            isUnlocked = false;
            isLocked = false;
            UpdateIconColor(GetColorByHex(lockedColorHex));
            if (connectHandler != null) connectHandler.UnlockConnectionImage(false);

            if (!wasUnlocked) return; // 没解锁过：上面已重置视觉/互斥锁，但不退点、无技能可重置

            if (skillTree != null && skillData != null) skillTree.AddSkillPoints(skillData.cost);

            // 通知 Player_SkillManager 取消该技能（未实现的技能类型返回 null，安全跳过）
            var skill = (skillTree != null && skillTree.skillManager != null && skillData != null)
                ? skillTree.skillManager.GetSkillByType(skillData.skillType) : null;
            if (skill != null) skill.ResetSkillUpgrade();
        }

        private void Unlock()
        {
            isUnlocked = true;
            UpdateIconColor(Color.white);
            LockConflictNodes();

            if (skillTree != null && skillData != null) skillTree.RemoveSkillPoints(skillData.cost);
            if (connectHandler != null) connectHandler.UnlockConnectionImage(true);

            // 通知 Player_SkillManager 按 skillData.skillType 启用技能（未实现类型返回 null，安全跳过）
            var skill = (skillTree != null && skillTree.skillManager != null && skillData != null)
                ? skillTree.skillManager.GetSkillByType(skillData.skillType) : null;
            if (skill != null) skill.SetSkillUpgrade(skillData.upgradeData);
        }

        private bool CanBeUnlocked()
        {
            if (isLocked || isUnlocked) return false;
            if (skillData == null || skillTree == null) return false;
            if (!skillTree.EnoughSkillPoints(skillData.cost)) return false;

            foreach (var node in neededNodes)
                if (node == null || !node.isUnlocked) return false;

            foreach (var node in conflictNodes)
                if (node != null && node.isUnlocked) return false;

            return true;
        }

        private void LockConflictNodes()
        {
            foreach (var node in conflictNodes)
                if (node != null) node.isLocked = true;
        }

        private void UpdateIconColor(Color color)
        {
            if (skillIcon == null) return;
            lastColor = skillIcon.color;
            skillIcon.color = color;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (CanBeUnlocked()) Unlock();
            else if (isLocked && ui != null && ui.skillToolTip != null) ui.skillToolTip.LockedSkillEffect();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (ui != null && ui.skillToolTip != null) ui.skillToolTip.ShowToolTip(true, rect, this);
            if (!isUnlocked || !isLocked) ToggleNodeHighlight(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (ui != null && ui.skillToolTip != null) ui.skillToolTip.ShowToolTip(false, rect);
            if (!isUnlocked || !isLocked) ToggleNodeHighlight(false);
        }

        private void ToggleNodeHighlight(bool highlight)
        {
            Color highlightColor = Color.white * .9f; highlightColor.a = 1;
            UpdateIconColor(highlight ? highlightColor : lastColor);
        }

        private Color GetColorByHex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        private void OnDisable()
        {
            if (isLocked) UpdateIconColor(GetColorByHex(lockedColorHex));
            if (isUnlocked) UpdateIconColor(Color.white);
        }

        private void OnValidate()
        {
            if (skillData == null) return;
            skillName = skillData.displayName;
            if (skillIcon != null) skillIcon.sprite = skillData.icon;
            skillCost = skillData.cost;
            gameObject.name = "UI_TreeNode - " + skillData.displayName;
        }
    }
}
