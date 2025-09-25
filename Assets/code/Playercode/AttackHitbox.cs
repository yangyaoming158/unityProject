using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AttackHitbox : MonoBehaviour
{
    private PlayerAttack playerAttack;

    void Start()
    {
        // 获取父物体上的主攻击脚本
        playerAttack = GetComponentInParent<PlayerAttack>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 当发生碰撞时，调用父物体上的伤害处理函数
        if (playerAttack != null)
        {
            playerAttack.DealDamage(collision);
        }
    }
}
