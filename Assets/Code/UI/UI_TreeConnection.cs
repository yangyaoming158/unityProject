using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 单根连线：按方向旋转 + 按长度拉伸 connectionLength，并把子节点连接点换算到父容器本地坐标。
    /// 对齐教程 UI_TreeConnection。
    /// </summary>
    public class UI_TreeConnection : MonoBehaviour
    {
        [SerializeField] private RectTransform rotationPoint;
        [SerializeField] private RectTransform connectionLength;
        [SerializeField] private RectTransform childNodeConnectionPoint;

        public void DirectConnection(NodeDirectionType direction, float length, float offset)
        {
            bool active = direction != NodeDirectionType.None;
            float finalLength = active ? length : 0f;
            float angle = GetDirectionAngle(direction);

            rotationPoint.localRotation = Quaternion.Euler(0f, 0f, angle + offset);
            connectionLength.sizeDelta = new Vector2(finalLength, connectionLength.sizeDelta.y);
        }

        public Image GetConnectionImage() => connectionLength.GetComponent<Image>();

        // 编辑器自动化用：指派三个关键 RectTransform。
        public void Configure(RectTransform rotation, RectTransform length, RectTransform childPoint)
        {
            rotationPoint = rotation;
            connectionLength = length;
            childNodeConnectionPoint = childPoint;
        }

        public Vector2 GetConnectionPoint(RectTransform rect)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect.parent as RectTransform, childNodeConnectionPoint.position, null, out var local);
            return local;
        }

        private float GetDirectionAngle(NodeDirectionType type) => type switch
        {
            NodeDirectionType.UpLeft => 135f,
            NodeDirectionType.Up => 90f,
            NodeDirectionType.UpRight => 45f,
            NodeDirectionType.Left => 180f,
            NodeDirectionType.Right => 0f,
            NodeDirectionType.DownLeft => -135f,
            NodeDirectionType.Down => -90f,
            NodeDirectionType.DownRight => -45f,
            _ => 0f,
        };
    }

    public enum NodeDirectionType
    {
        None, UpLeft, Up, UpRight, Left, Right, DownLeft, Down, DownRight
    }
}
