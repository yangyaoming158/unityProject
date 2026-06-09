using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>一条父→子连线的配置：目标子节点、方向、长度、旋转微调。</summary>
    [Serializable]
    public class UI_TreeConnectDetails
    {
        public UI_TreeConnectHandler childNode;
        public NodeDirectionType direction;
        [Range(100f, 350f)] public float length = 150f;
        [Range(-50f, 50f)] public float rotation;
    }

    /// <summary>
    /// 节点连线管理（挂每个节点）：把每条 connectionDetails 应用到对应 connection，定位子节点并画线。
    /// [ExecuteAlways] 让编辑期改 direction/length 即时可见。对齐教程 UI_TreeConnectHandler。
    /// </summary>
    [ExecuteAlways]
    public class UI_TreeConnectHandler : MonoBehaviour
    {
        private RectTransform rect => GetComponent<RectTransform>();
        [SerializeField] private UI_TreeConnectDetails[] connectionDetails;
        [SerializeField] private UI_TreeConnection[] connections;

        private Image connectionImage;
        private Color originalColor;

        private void Awake()
        {
            if (connectionImage != null) originalColor = connectionImage.color;
        }

        private void OnValidate()
        {
            if (connectionDetails == null || connectionDetails.Length <= 0) return;
            if (connections == null || connectionDetails.Length != connections.Length)
            {
                Debug.Log("连线数量应与 connectionDetails 数量一致 - " + gameObject.name);
                return;
            }
            UpdateConnections();
        }

        public void UpdateConnections()
        {
            // 叶子节点（无子连线）合法：未 Configure 时数组为 null，直接跳过避免 NRE
            if (connectionDetails == null || connections == null) return;

            for (int i = 0; i < connectionDetails.Length; i++)
            {
                var detail = connectionDetails[i];
                var connection = connections[i];
                if (connection == null) continue;

                Vector2 targetPosition = connection.GetConnectionPoint(rect);
                Image img = connection.GetConnectionImage();

                connection.DirectConnection(detail.direction, detail.length, detail.rotation);

                if (detail.childNode == null) continue;
                detail.childNode.SetPosition(targetPosition);
                detail.childNode.SetConnectionImage(img);
                detail.childNode.transform.SetAsLastSibling();
            }
        }

        public void UpdateAllConnections()
        {
            UpdateConnections();
            foreach (var node in connectionDetails)
            {
                if (node == null || node.childNode == null) continue;
                node.childNode.UpdateConnections();
            }
        }

        public void UnlockConnectionImage(bool unlocked)
        {
            if (connectionImage == null) return;
            connectionImage.color = unlocked ? Color.white : originalColor;
        }

        public void SetConnectionImage(Image image) => connectionImage = image;
        public void SetPosition(Vector2 position) => rect.anchoredPosition = position;

        // 编辑器自动化用：一次性配好连线明细与连线实例（数量需一致）。
        public void Configure(UI_TreeConnectDetails[] details, UI_TreeConnection[] conns)
        {
            connectionDetails = details;
            connections = conns;
        }
    }
}
