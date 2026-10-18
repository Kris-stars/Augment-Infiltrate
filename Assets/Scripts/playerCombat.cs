using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class playerCombat : MonoBehaviour
{

    Animator animator;
    private PlayerMovement pm;


    public bool attacking;
    public bool blocking;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
      
    }

    // Update is called once per frame
    void Update()
    {
        pm = GetComponent<PlayerMovement>();
    }
    void OnBlock()
    {
        // Trigger the Attack Animation
        blocking = true;
        animator.SetTrigger("Block" );
        


    }

    void OnAttack()
    {
        // Trigger the Attack Animation
        animator.SetTrigger("Attack");
        attacking = true;

    }

    private void OnTriggerEnter(Collider other)
    {
        
        if (other.CompareTag("Enemy"))
        {


            if (blocking)
            {
                //if (other.GetComponent<EnemyAI>().currentState == EnemyAI.State.Attack)
                //{
                //    other.GetComponent<EnemyAI>().currentState = EnemyAI.State.Stuned;
                //    Debug.Log("Enemy is stunned! FFFFFFFFFFOOOOOOORRRSSSSSSSUUUUUREEEEEEEE");

                //}
                blocking = false;
            }

            if (attacking)
            {
                //other.GetComponent<EnemyAI>().currentState = EnemyAI.State.Stuned;
                //Debug.Log("Enemy is attacked");
                attacking = false;
            }
            if(pm.sliding)
            {
                other.GetComponent<EnemyAI>().currentState = EnemyAI.State.Stuned;
                //Debug.Log("Enemy is slide stunned!");
                pm.sliding = false;
               
            }


        }
    }

}
