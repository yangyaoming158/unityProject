using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 要求挂载此脚本的对象必须有 Rigidbody2D 和 Collider2D
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public abstract class CollectibleBase : MonoBehaviour, ICollectible
{
    [Header("Base Settings")]
    [SerializeField] private float _lifeTime = 10f; // 物品在被销毁前的存在时间

    [Header("Absorption Settings")]
    [SerializeField] private float _absorptionRadius = 3f; // 开始被吸附的半径
    [SerializeField] private float _absorptionSpeed = 5f;  // 吸附速度
    [SerializeField] private LayerMask _playerLayer;      // 玩家所在的层

    private Transform _playerTransform;
    private bool _isBeingAbsorbed = false;

    protected virtual void Start()
    {
        // 自动销毁计时
        Destroy(gameObject, _lifeTime);
    }

    protected virtual void FixedUpdate()
    {
        // 如果不在吸附状态，就检测玩家
        if (!_isBeingAbsorbed)
        {
            DetectPlayer();
        }
        else if (_playerTransform != null) // 如果在吸附状态，就飞向玩家
        {
            MoveTowardsPlayer();
        }
    }

    private void DetectPlayer()
    {
        // 在一个圆形范围内检测玩家
        Collider2D playerCollider = Physics2D.OverlapCircle(transform.position, _absorptionRadius, _playerLayer);

        if (playerCollider != null)
        {
            _playerTransform = playerCollider.transform;
            _isBeingAbsorbed = true;
        }
    }

    private void MoveTowardsPlayer()
    {
        // 计算朝向玩家的方向
        Vector2 direction = (_playerTransform.position - transform.position).normalized;

        // 使用 Rigidbody 移动，物理效果更佳
        GetComponent<Rigidbody2D>().velocity = direction * _absorptionSpeed;
    }

    // 这是留给子类去具体实现的方法
    public abstract void Collect();

    // 当物品碰到任何东西时
    public virtual void OnTriggerEnter2D(Collider2D other)
    {
        // 检查碰到的是否是玩家
        if (((1 << other.gameObject.layer) & _playerLayer) != 0)
        {
            Debug.Log($"[Trigger] {gameObject.name} 碰到 {other.name}, layer={other.gameObject.layer}");
            Collect(); // 调用收集方法
            
        }
    }
}
