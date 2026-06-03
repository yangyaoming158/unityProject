using UnityEngine;
using Game.Core;

namespace Game.UI
{
    /// <summary>
    /// 让世界空间小血条在实体翻转时保持正向显示。
    /// 本项目实体通过根节点 localScale.x 取负来翻转朝向，作为子物体的血条会被一并镜像
    /// （填充方向反向）。这里在 LateUpdate 反向抵消根节点的 X 符号，使血条始终朝右填充。
    /// 对齐教程 UI_MiniHealthBar “翻转时保持可读”的意图，但适配本项目的 localScale 翻转方式。
    /// </summary>
    public class UI_MiniHealthBar : MonoBehaviour
    {
        private Transform _flipRoot;   // 会翻转的实体根节点
        private float _baseScaleX;     // 自身初始 localScale.x 的绝对值

        private void Awake()
        {
            Entity entity = GetComponentInParent<Entity>();
            _flipRoot = entity != null ? entity.transform : transform.root;
            _baseScaleX = Mathf.Abs(transform.localScale.x);
        }

        private void LateUpdate()
        {
            if (_flipRoot == null) return;

            // world.x = root.x * self.x；令 self.x = |base| * sign(root.x)，
            // 则 world.x = |base| * |root.x| 恒为正，血条不再被镜像。
            float sign = Mathf.Sign(_flipRoot.localScale.x);
            Vector3 s = transform.localScale;
            s.x = _baseScaleX * sign;
            transform.localScale = s;
        }
    }
}
