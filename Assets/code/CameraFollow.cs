using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothing;
    public Vector2 maxposition;
    public Vector2 minposition;
    void Start()
    {
        GameController.camshake = GameObject.FindGameObjectWithTag("camerashake").GetComponent<CameraShake>();
    }

    private void LateUpdate()
    {
       
    }

    private void FixedUpdate()
    {
        if (target != null)
        {
            if (transform.position != target.position)
            {
                Vector3 targetpo = target.position;
                //Mathf.Clamp 的作用是限制一个值在指定范围内，确保它不会小于最小值或大于最大值。
                //Unity 的 Mathf 类提供了这个函数，广泛用于游戏开发中，例如限制角色的移动范围、血量、角度等。
                targetpo.x = Mathf.Clamp(targetpo.x, minposition.x, maxposition.x);
                targetpo.y = Mathf.Clamp(targetpo.y, minposition.y, maxposition.y);
                transform.position = Vector3.Lerp(transform.position, targetpo, smoothing);
            }
        }
    }

    void Update()
    {
        
    }

    public void setCamPosition(Vector2 minpos,Vector2 maxpos) // 用于在别的场景设置摄像机跟随范围
    {
        minposition = minpos;

        maxposition = maxpos;
    }
}
