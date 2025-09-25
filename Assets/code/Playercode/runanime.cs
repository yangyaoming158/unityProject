using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class runanime : MonoBehaviour
{
    private Animator animator;
    public float runspeed;
    public new Rigidbody2D rigidbody;
    // Start is called before the first frame update
    void Start()
    {
        animator = GetComponent<Animator>();
        rigidbody = GetComponent<Rigidbody2D>();
    }

    // Update is called once per frame
    void Update()
    {
       
        bool playerhasspeed = Mathf.Abs(rigidbody.velocity.x)>Mathf.Epsilon; // 如果速度发生变化
        animator.SetBool("run", playerhasspeed);
        animator.SetBool("idle", false);
    }
}
