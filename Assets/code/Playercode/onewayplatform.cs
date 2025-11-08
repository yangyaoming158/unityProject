using UnityEngine;
using System.Collections;

public class Onewayplatform : MonoBehaviour // 替换成你的脚本名
{
    [SerializeField] private LayerMask platformLayer;

    private bool isDropping = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.S) && !isDropping)
        {
            StartCoroutine(PlatformDropCoroutine());
        }
    }

    IEnumerator PlatformDropCoroutine()
    {
        isDropping = true;
        // 临时禁用玩家和平台之间的碰撞
        // 找到脚下的所有平台
        var hits = Physics2D.RaycastAll(transform.position, Vector2.down, 1f);
        foreach (var hit in hits)
        {
            if (hit.collider != null && hit.collider.TryGetComponent(out PlatformEffector2D effector))
            {
                // 临时禁用表面角度，让角色能穿过
                effector.surfaceArc = 0f;
                yield return new WaitForSeconds(0.2f);
                effector.surfaceArc = 180f;
            }
        }
        isDropping = false;
        Debug.Log("Drop triggered: ignoring collision for 0.2s");
    }

}