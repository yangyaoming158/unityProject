using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class playermove : MonoBehaviour, IGetdamage
{

    public int health; // 血条
    public float invincibleTime; // 无敌时间（替代原来的 time）
    public int numflash; // 角色闪烁次数

                          
    //private GameObject currentOneWayPlatform;// 新增一个变量来存储当前站立的平台
 
    public Animator animator;
    public CapsuleCollider2D myCapsule;
    [SerializeField] private Renderer myRenderer;
    public Rigidbody2D rigidbody;
    //public Screenfalsh sr;
    private bool isInvincible; // 无敌状态标志
    

    void Start()
    {
       
        isInvincible = false; // 初始化无敌状态
        HealthBar.currentHealth = health;
        HealthBar.maxHealth = health;
    }

    void Update()
    {
        //if (GameController.gameIsAlive)
        //{
        //    HandleOneWayPlatform();
        //}
        
    }

    

    public void TakeDamage(int damage)
    {

        //sr.FlashScreen();

        // 如果处于无敌状态，则不处理伤害
        if (isInvincible)
        {
            return;
        }

        health -= damage;
        if (health < 0)
        {
            health = 0;
        }
        HealthBar.currentHealth = health; // 降低血量条
        animator.SetTrigger("hit"); // 播放受击动画

        // 进入无敌状态
        StartCoroutine(EnterInvincibleState());

        if (health <= 0)
        {
            rigidbody.velocity = new Vector2(0.0f, 0.0f); // 立即将一个游戏对象（GameObject）的物理速度设置为零，使其瞬间停止运动。
            GameController.gameIsAlive = false; // 结束游戏控制
            animator.SetTrigger("die");
            Destroy(gameObject,3); // 三秒后销毁角色
            // 死亡动画
        }
        
    }

    IEnumerator EnterInvincibleState()
    {
        isInvincible = true;
        StartCoroutine(playerFlash(numflash)); // 受击后无敌闪烁
        yield return new WaitForSeconds(invincibleTime); // 等待无敌时间结束
        isInvincible = false;
    }

    IEnumerator playerFlash(int numFlash) // 角色闪烁
    {
        for(int i = 0; i < numFlash * 2; i++)
        {
            myRenderer.enabled = !myRenderer.enabled;
            yield return new WaitForSeconds(0.1f); // 设置闪烁频率
        }
        myRenderer.enabled = true;
    }

    //void HandleOneWayPlatform() // 单向跳跃平台
    //{
    //    // 当按下下方向键 (S键或手柄下) 并且脚下有平台时
    //    if (Input.GetAxis("Vertical") < -0.1f && currentOneWayPlatform != null)
    //    {
    //        StartCoroutine(DisableCollision());
    //    }
    //}

    ///// <summary>
    ///// 当进入平台碰撞体时触发
    ///// </summary>
    //private void OnCollisionEnter2D(Collision2D collision)
    //{
    //    if (collision.gameObject.CompareTag("OneWayPlatform"))
    //    {
    //        currentOneWayPlatform = collision.gameObject;
    //    }
    //}

    ///// <summary>
    ///// 当离开平台碰撞体时触发
    ///// </summary>
    //private void OnCollisionExit2D(Collision2D collision)
    //{
    //    if (collision.gameObject.CompareTag("OneWayPlatform"))
    //    {
    //        currentOneWayPlatform = null;
    //    }
    //}

    ///// <summary>
    ///// 临时禁用碰撞的协程
    ///// </summary>
    //private IEnumerator DisableCollision()
    //{
    //    // 获取当前平台的Collider2D组件
        
    //    CompositeCollider2D platformCollider = currentOneWayPlatform.GetComponent<CompositeCollider2D>();

    //    if (platformCollider != null)
    //    {
    //        // 关键：只忽略玩家和当前这个平台之间的碰撞
    //        Physics2D.IgnoreCollision(myCapsule, platformCollider, true);

    //        // 等待一小段时间后恢复碰撞，确保玩家已经穿过平台
    //        yield return new WaitForSeconds(0.5f);

    //        // 恢复碰撞，这样玩家下次跳上来时还能站住
    //        Physics2D.IgnoreCollision(myCapsule, platformCollider, false);
    //    }
    //}

}

