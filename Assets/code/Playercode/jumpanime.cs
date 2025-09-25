using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class jumpanime : MonoBehaviour
{
    public Animator animator;
    
    public new Rigidbody2D rigidbody;

    public float isjump = 0;

    public playermove playermove;


    void Start()
    {
        animator = GetComponent<Animator>();
        rigidbody = GetComponent<Rigidbody2D>();
        playermove = GetComponent<playermove>();
    }

    
    void Update()
    {
        
        
        if (rigidbody.velocity.y > 0.1f)
        {
            isjump = 1f;
            animator.SetBool("idle", false);

        }
        else if (rigidbody.velocity.y < 0.0f&& playermove.isGround is false)
        {
            isjump = 0.5f;
            animator.SetBool("idle", false);
        }
        else if(playermove.isGround is true)
        {
            isjump = 0f;
            animator.SetBool("idle", true);
        }
        
        
        animator.SetFloat("jump", isjump);

        

    }
  
}
