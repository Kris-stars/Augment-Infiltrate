using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class playerCombat : MonoBehaviour
{

    Animator animator;
    private PlayerMovement pm;
    private Rigidbody rb;


    [Header("Damage")]
    public float baseDamage = 5f;
    public float damageMultiplier = 5f;

    public bool attacking;
    public bool blocking;


    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();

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
               
                blocking = false;
            }

            if (attacking)
            {

                // Get the enemy
                EnemyAI enemy = other.GetComponentInParent<EnemyAI>();

                if (enemy != null)
                {
                    // Get the player's horizontal speed
                    Vector3 velocity = rb.linearVelocity;
                    velocity.y = 0f;

                    float currentSpeed = velocity.magnitude;

                    // Calculate damage using player speed
                    float damage = baseDamage +
                        currentSpeed * damageMultiplier;

                    // Damage the enemy
                    enemy.TakeDamage(damage);

                    Debug.Log("Damage dealt: " + damage);
                }

                attacking = false;
            }
            if(pm.sliding)
            {
                other.GetComponent<EnemyAI>().currentState = EnemyAI.State.Stuned;
                
                pm.sliding = false;
               
            }


        }
    }

}
