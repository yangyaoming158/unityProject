using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spike : MonoBehaviour
{
    public int damage;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnTriggerStay2D(Collider2D collision)
    {

        IGetdamage damageable = collision.gameObject.GetComponentInChildren<IGetdamage>(); // 通过检测伤害接口来实现
        if (damageable != null && GameController.gameIsAlive)
        {
            Debug.Log("Hit a damageable object!");
            damageable.TakeDamage(damage);
        }
    }
}
