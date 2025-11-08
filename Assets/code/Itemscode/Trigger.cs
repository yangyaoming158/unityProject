using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Trigger : MonoBehaviour
{
    // 在 Inspector 中，将父对象上的 CollectibleBase 脚本拖拽到这里
    public CollectibleBase parentCollectible;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (parentCollectible != null)
        {
            // 调用父对象上的 OnTriggerEnter2D 方法
            parentCollectible.OnTriggerEnter2D(other);
        }
    }
}
