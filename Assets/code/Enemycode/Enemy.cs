using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Enemy : MonoBehaviour,IGetdamage
{

    [SerializeField] private int health;
    [SerializeField] private int damage;
    [SerializeField] private float flashtime;

    [SerializeField] private GameObject bloodeffect;
    [SerializeField] private GameObject dropCoin;

    [SerializeField] private Color originalColor;
    [SerializeField] private SpriteRenderer sr;
    public void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        originalColor = sr.color; // 初始化颜色
    }

    
    public void Update()
    {
        if (health <= 0)
        {
            Instantiate(dropCoin, transform.position, Quaternion.identity);
            Destroy(gameObject);
            
        }
    }

    public void TakeDamage(int damage) // 判定受伤
    {
        health -= damage;
        FlashColor(flashtime); // 如果受伤则闪烁红光
        //Instantiate 的主要作用是克隆一个对象（可以是 GameObject 或其他 Unity 对象，例如预制体 Prefab）
        //并将其放入场景中
        //它允许你在运行时动态创建对象，适用于需要生成新对象的场景。
        //可以实例化后并指定生成位置和旋转
        Instantiate(bloodeffect, transform.position, Quaternion.identity);
        GameController.camshake.Shake(); // 调用CameraShake类中的Shake以实现镜头震动
    }

    void FlashColor(float time)
    {
        sr.color = Color.red;
        Invoke("ResetColor", time); // 在一定时间后调用恢复原色
    }
    void ResetColor()
    {
        sr.color = originalColor;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {

        //if (collision.gameObject.CompareTag("Player")&&collision.GetType().ToString() == "UnityEngine.CapsuleCollider2D")// 匹配标签为"Player"的游戏物体
        //{
        //    collision.GetComponent<playermove>().TakeDamage(damage); // 如果发生正确碰撞，就调用造成伤害
        //}
        IGetdamage damageable = collision.gameObject.GetComponentInChildren<IGetdamage>(); // 通过检测伤害接口来实现
        if (damageable != null&&GameController.gameIsAlive)
        {
            Debug.Log("Hit a damageable object!");
            damageable.TakeDamage(damage);
        }
    }

}
