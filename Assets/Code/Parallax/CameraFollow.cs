using UnityEngine;

namespace Game.Parallax
{
    using Unity.Cinemachine; // 注意：Unity 6 / Cinemachine 3.x 命名空间可能不同，旧版用 Cinemachine

    public class CameraFollow : MonoBehaviour
    {
        [Header("References")]
        public CinemachineCamera cmCamera; // 引用你的虚拟相机
        public Rigidbody2D playerRb;       // 引用角色的刚体

        [Header("Settings")]
        public float jumpDamping = 1f;     // 跳跃/平地时的平滑度 (慢)
        public float fallDamping = 0.2f;   // 下落时的平滑度 (快)
        public float fallThreshold = -0.1f; // 下落速度阈值

        private CinemachinePositionComposer _composer;

        void Start()
        {
            if (cmCamera != null)
            {
                // 获取 Position Composer 组件
                _composer = cmCamera.GetComponent<CinemachinePositionComposer>();
            }
        }

        void Update()
        {
            if (_composer == null || playerRb == null) return;

            // 检测玩家 Y 轴速度
            if (playerRb.linearVelocity.y < fallThreshold) // Unity 6 用 linearVelocity，旧版用 velocity
            {
                // 正在下落：让相机跟紧点
                _composer.Damping.y = fallDamping;
            }
            else
            {
                // 正在上升或站立：让相机平滑点
                _composer.Damping.y = jumpDamping;
            }
        }
    }
}
