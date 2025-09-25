using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class enemybat : Enemy
{
    public float startwaittime;
    public float speed;
    private float waittime;

    public Transform movepos;
    public Transform leftpos;
    public Transform rightpos;
    public void Start()
    {
        base.Start();
        waittime = startwaittime; // 初始化等待时间
        movepos.position = GetRandomPos(); // 初始化目标位置
    }

   
    public void Update()
    {
        base.Update();// 调用的是基类的 Update 方法，而不是当前类的重写版本。

        // 移动至目标位置
        transform.position = Vector2.MoveTowards(transform.position, movepos.position, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, movepos.position) < 0.1f) // 接近目标位置就调整等待时间
        {
            if (waittime <= 0)
            {
                movepos.position = GetRandomPos(); // 等待时间结束获取下一个随机位置
                waittime = startwaittime; // 重置等待时间
            }
            else
            {
                waittime -= Time.deltaTime; // 递减等待时间
            }
        }
    }

    Vector2 GetRandomPos()
    {
        // 获取随机位置
        Vector2 randpos = new Vector2(UnityEngine.Random.Range(leftpos.position.x, rightpos.position.x), UnityEngine.Random.Range(leftpos.position.y, rightpos.position.y));
        return randpos;
    }
}
