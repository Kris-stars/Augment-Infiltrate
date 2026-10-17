using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; 

public class Sliding : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    public Transform playerObj;
    private Rigidbody rb;
    private PlayerMovement pm;
    Animator animator;

    [Header("Sliding")]
    public float maxSlideTime;
    public float slideForce;
    private float slideTimer;


    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        animator = GetComponent<Animator>();

    }

    public void OnCrouch(InputValue value)
    {
        if (value.isPressed && pm.moveInput != Vector2.zero && pm.sprintHeld)
        {

            StartSlide();
        }

    }

    private void FixedUpdate()
    {
        //if (pm.sliding)
        //    SlidingMovement();
        if (!pm.sliding) return;

        if (!pm.crouchHeld)
            StopSlide();
        else
            SlidingMovement();
    }

    private void StartSlide()
    {
        pm.sliding = true;
        animator.SetBool("Slide", true);


        rb.AddForce(Vector3.down * 5f, ForceMode.Impulse);

        slideTimer = maxSlideTime;
    }

    private void SlidingMovement()
    {
        Vector3 inputDirection = orientation.forward * pm.moveInput.y + orientation.right * pm.moveInput.x;

        // sliding normal
        if (!pm.OnSlope() || rb.linearVelocity.y > -0.1f)
        {
            rb.AddForce(inputDirection.normalized * slideForce, ForceMode.Force);

            slideTimer -= Time.deltaTime;
        }

        // sliding down a slope
        else
        {
            rb.AddForce(pm.GetSlopeMoveDirection(inputDirection) * slideForce, ForceMode.Force);
        }

        if (slideTimer <= 0)
            StopSlide();
    }

    private void StopSlide()
    {
        pm.sliding = false;

        animator.SetBool("Slide", false);
        
    }
}