using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// controls player attacks blocking and damage
public class playerCombat : MonoBehaviour
{

    Animator animator;
    private PlayerMovement pm;
    private Rigidbody rb;
    private Sliding sliding;
    public Animator armsAnimator;


    [Header("Damage")]
    public float baseDamage = 5f;
    public float damageMultiplier = 5f;

    public bool attacking;


    public float attackDuration = 0.3f;

    [Header("Combat Sounds")]
    public AudioClip attackSound;
    public AudioClip blockSound;
    public AudioClip enemyHitSound;


    // get the player components
    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        sliding = GetComponent<Sliding>();
    }
    // block and play the animations and sound
    void OnBlock()
    {
        // play the block animation
        animator.SetTrigger("Block");
        armsAnimator.SetTrigger("Block");
        pm.audioSource.PlayOneShot(blockSound);



    }

    // start an attack if not already attacking
    void OnAttack()
    {
        if (attacking)
            return;

        animator.SetTrigger("Attack");
        armsAnimator.SetTrigger("Attack");
        pm.audioSource.PlayOneShot(attackSound);

        attacking = true;

        // stop the attack after its duration
        Invoke(nameof(StopAttack), attackDuration);

    }

    // end the current attack
    private void StopAttack()
    {
        attacking = false;
    }

    // calculate and apply damage to an enemy
    private void DealDamage(EnemyAI enemy)
    {
        // get horizontal player speed
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        float currentSpeed = velocity.magnitude;

        // calculate damage using speed
        float damage = baseDamage +
            currentSpeed * damageMultiplier;

        // damage the enemy
        enemy.TakeDamage(damage);
        pm.audioSource.PlayOneShot(enemyHitSound);

        // finish the attack
        CancelInvoke(nameof(StopAttack));
        StopAttack();
    }

    // check for enemies entering the player trigger
    private void OnTriggerEnter(Collider other)
    {

        if (!other.CompareTag("Enemy"))
            return;

        EnemyAI enemy =
            other.GetComponentInParent<EnemyAI>();

        if (enemy == null)
            return;

        // attack damage
        if (attacking)
        {
            DealDamage(enemy);
        }

        // sliding stun
        if (pm.sliding)
        {
            enemy.EnterStun();
            sliding.StopSlide();
        }

    }

    // check for enemies already inside the trigger
    private void OnTriggerStay(Collider other)
    {
        if (!attacking)
            return;

        if (!other.CompareTag("Enemy"))
            return;

        EnemyAI enemy =
            other.GetComponentInParent<EnemyAI>();

        if (enemy == null)
            return;

        DealDamage(enemy);
    }
}



