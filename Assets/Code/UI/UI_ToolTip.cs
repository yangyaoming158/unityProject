using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 悬浮提示基类：显示/隐藏（隐藏=移出屏幕）、按目标在屏幕中的位置自适应摆放、富文本上色。
    /// 对齐教程 UI_ToolTip。技能专用提示见子类 UI_SkillToolTip。
    /// </summary>
    public class UI_ToolTip : MonoBehaviour
    {
        private RectTransform rect;
        [SerializeField] private Vector2 offset = new Vector2(300, 20);

        protected virtual void Awake()
        {
            rect = GetComponent<RectTransform>();
            rect.position = new Vector2(9999, 9999); // 启动即移出屏幕隐藏，hover 时才出现
        }

        public virtual void ShowToolTip(bool show, RectTransform targetRect)
        {
            if (!show) { rect.position = new Vector2(9999, 9999); return; }
            UpdatePosition(targetRect);
        }

        private void UpdatePosition(RectTransform targetRect)
        {
            if (targetRect == null) return;

            float screenCenterX = Screen.width / 2f;
            float screenTop = Screen.height;
            float screenBottom = 0;

            Vector2 targetPosition = targetRect.position;
            targetPosition.x = targetPosition.x > screenCenterX ? targetPosition.x - offset.x : targetPosition.x + offset.x;

            float verticalHalf = rect.sizeDelta.y / 2f;
            float topY = targetPosition.y + verticalHalf;
            float bottomY = targetPosition.y - verticalHalf;

            if (topY > screenTop) targetPosition.y = screenTop - verticalHalf - offset.y;
            else if (bottomY < screenBottom) targetPosition.y = screenBottom + verticalHalf + offset.y;

            rect.position = targetPosition;
        }

        protected string GetColoredText(string color, string text) => $"<color={color}>{text}</color>";
    }
}
