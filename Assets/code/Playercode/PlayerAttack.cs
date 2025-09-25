using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("攻击参数")]
    public int damage = 10;

    [Header("组件引用")]
    public Animator animator;
    public PolygonCollider2D attackHitbox;

    private bool isAttacking = false;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (attackHitbox != null) attackHitbox.enabled = false;
        else Debug.LogError("请将攻击范围的 PolygonCollider2D 拖拽到 PlayerAttack 脚本上！");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F) && GameController.gameIsAlive && !isAttacking)
        {
            isAttacking = true; // 上锁
            animator.SetTrigger("attack"); // 播放动画
        }
    }

    // ============== 以下是给动画事件调用的公共函数 ==============

    // 将在攻击动画的关键帧（例如，武器挥到最大范围时）被调用
    public void EnableAttackHitbox()
    {
        if (attackHitbox != null)
        {
            attackHitbox.enabled = true;
        }
    }

    // 将在攻击判定的结束帧被调用
    public void DisableAttackHitbox()
    {
        if (attackHitbox != null)
        {
            attackHitbox.enabled = false;
        }
    }

   
    // 这个方法现在会被 AttackStateExitBehaviour 调用
    public void AttackFinished()
    {
        isAttacking = false; // 解锁，允许下一次攻击
    }

    // 伤害判定逻辑仍然由子物体上的 AttackHitbox.cs 脚本来触发
    public void DealDamage(Collider2D collision)
    {
        IGetdamage damageable = collision.GetComponent<IGetdamage>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage);
        }
    }
}
