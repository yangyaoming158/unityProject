using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 让一次性 VFX 持续跟随并居中到目标实体：每帧(LateUpdate)把自身定位到目标 <see cref="Collider2D"/>
    /// 的水平中心、底边。用于落雷等"必须稳定劈在身上"的特效——抵消目标移动、以及动画姿态/翻转导致的
    /// 渲染中心抖动。世界空间定位，不受目标 localScale 翻转影响。目标销毁后停在原地、不报错。
    /// </summary>
    public class VFX_FollowTarget : MonoBehaviour
    {
        private Transform _target;
        private Collider2D _anchor;   // 稳定锚点（不随动画姿态抖动），可空则回退到 _target.position
        private Vector2 _visualOffset; // 贴图几何中心相对自身原点的偏移（已含缩放）：轴心无关地把视觉中心对到锚点中心
        private bool _ready;

        public void Init(Transform target, Collider2D anchor, Vector2 visualOffset)
        {
            _target = target;
            _anchor = anchor;
            _visualOffset = visualOffset;
            _ready = true;
            Reposition();
        }

        private void LateUpdate()
        {
            if (_ready) Reposition();
        }

        private void Reposition()
        {
            if (_target == null) return; // 目标已销毁：停在最后位置
            Bounds b = _anchor != null
                ? _anchor.bounds
                : new Bounds(_target.position, Vector3.one * 2f);

            // 让贴图视觉中心 = 锚点中心：position = 锚点中心 - 视觉中心偏移（兼容任意轴心）
            transform.position = new Vector3(
                b.center.x - _visualOffset.x,
                b.center.y - _visualOffset.y,
                transform.position.z);
        }
    }
}
