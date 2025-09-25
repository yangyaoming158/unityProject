using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class movingplatform : MonoBehaviour
{
    public float waitTime = 0.5f; // 初始等待时间，可以设置为你想要的值
    public float speed;
    public Transform[] movepos;

    private int i;
    private Transform playerDefTrans;
    private Rigidbody2D rb; // 引用平台的 Rigidbody2D
    private float waitTimer; // 用一个新的计时器变量

    void Start()
    {
        // 缓存组件，性能更好
        rb = GetComponent<Rigidbody2D>();

        // 确保平台有 Rigidbody2D 并且是 Kinematic
        if (rb == null || !rb.isKinematic)
        {
            Debug.LogError("Moving Platform requires a Kinematic Rigidbody2D component!", this);
            this.enabled = false; // 禁用脚本以防出错
            return;
        }

        i = 1;
        // 最好不要在 Start 中使用 Find，如果找不到会报错。可以考虑用更安全的方式传递玩家引用。
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            playerDefTrans = playerObject.transform.parent;
        }

        waitTimer = waitTime;
    }

    // 所有的物理相关移动都应该在 FixedUpdate 中
    void FixedUpdate()
    {
        // 计算下一帧的目标位置
        transform.position = Vector2.MoveTowards(transform.position, movepos[i].position, speed * Time.fixedDeltaTime);

        // 使用 Rigidbody2D 的 MovePosition 来移动，这能保证物理上的平滑
        //rb.MovePosition(targetPosition);

        // 检查是否到达目标点
        if (Vector2.Distance(transform.position, movepos[i].position) < 0.1f)
        {
            if (waitTimer <= 0.0f)
            {
                // 切换目标点
                i = (i + 1) % movepos.Length; // 使用取模运算，更灵活，可以支持2个以上的点
                // 重置计时器
                waitTimer = waitTime;
            }
            else
            {
                // 开始计时
                waitTimer -= Time.fixedDeltaTime;
            }
        }
    }

    // OnTriggerEnter/Exit 逻辑保持不变，因为父子关系是处理站立在平台上的最简单方法
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && collision.GetType().ToString() == "UnityEngine.BoxCollider2D")
        {
            collision.gameObject.transform.parent = gameObject.transform;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") && collision.GetType().ToString() == "UnityEngine.BoxCollider2D")
        {
            collision.gameObject.transform.parent = playerDefTrans;
        }
    }
}
