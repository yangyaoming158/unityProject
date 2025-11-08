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

    private Vector2 _velocity; // 平台的移动速度
    private Vector2 _lastPosition;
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
        //GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        //if (playerObject != null)
        //{
        //    playerDefTrans = playerObject.transform.parent;
        //}

        waitTimer = waitTime;
        _lastPosition = rb.position;
    }

    // 所有的物理相关移动都应该在 FixedUpdate 中
    void FixedUpdate()
    {
        // 计算下一帧的目标位置
        Vector2 targetPosition = Vector2.MoveTowards(transform.position, movepos[i].position, speed * Time.fixedDeltaTime);
        rb.MovePosition(targetPosition);
        // 使用 Rigidbody2D 的 MovePosition 来移动，这能保证物理上的平滑
        //rb.MovePosition(targetPosition);

        _velocity = (rb.position - _lastPosition) / Time.fixedDeltaTime;
        _lastPosition = rb.position;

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
       if(collision.TryGetComponent<PlayerController>(out var player))
        {

        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        Debug.Log("Player is staying on the platform! Object: " + collision.name);
        // 在玩家停留在平台上时，持续告诉玩家平台的速度
        if (collision.TryGetComponent<PlayerController>(out var player))
        {
            player.AddExternalVelocity(_velocity);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        // 玩家离开时，也需要告诉玩家
        if (collision.TryGetComponent<PlayerController>(out var player))
        {
            // 可以在这里传递一个零向量，但更好的方式是在玩家脚本里处理
        }
    }
}
