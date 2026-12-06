using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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


    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        sliding = GetComponent<Sliding>();
    }
    void OnBlock()
    {
        // Trigger the Attack Animation
        animator.SetTrigger("Block");
        armsAnimator.SetTrigger("Block");



    }

    void OnAttack()
    {
        if (attacking)
            return;

        animator.SetTrigger("Attack");
        armsAnimator.SetTrigger("Attack");

        attacking = true;

        Invoke(nameof(StopAttack), attackDuration);

    }

    private void StopAttack()
    {
        attacking = false;
    }

    private void DealDamage(EnemyAI enemy)
    {
        // Get horizontal player speed
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;

        float currentSpeed = velocity.magnitude;

        // Calculate damage using speed
        float damage = baseDamage +
            currentSpeed * damageMultiplier;

        // Damage the enemy
        enemy.TakeDamage(damage);

        Debug.Log("Damage dealt: " + damage);

        // Finish the attack
        CancelInvoke(nameof(StopAttack));
        StopAttack();
    }

    private void OnTriggerEnter(Collider other)
    {

        if (!other.CompareTag("Enemy"))
            return;

        EnemyAI enemy =
            other.GetComponentInParent<EnemyAI>();

        if (enemy == null)
            return;

        // Attack damage
        if (attacking)
        {
            DealDamage(enemy);
        }

        // Sliding stun
        if (pm.sliding)
        {
            enemy.EnterStun();
            sliding.StopSlide();
        }

    }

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
