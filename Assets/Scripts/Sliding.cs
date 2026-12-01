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
    public float slideDeceleration = 5f;
    public float minSlideSpeed = 2f;
    public float minSlideAngle = 25f;


    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        animator = GetComponent<Animator>();

    }

    public void OnCrouch(InputValue value)
    {
        Vector3 flatVelocity = new Vector3(
        rb.linearVelocity.x,
        0f,
        rb.linearVelocity.z);

        float currentSpeed = flatVelocity.magnitude;

        if (value.isPressed && currentSpeed > minSlideSpeed)
        {
            StartSlide();
        }

    }

    private void FixedUpdate()
    {
        if (!pm.sliding &&
        pm.crouchHeld &&
        pm.IsGrounded &&
        pm.OnSlope() &&
        pm.GetSlopeAngle() >= minSlideAngle &&
        !pm.dashing &&
        !pm.wallRunning &&
        !pm.activeGrapple)
        {
            StartSlide();
        }

        // Stop here if the player is not sliding
        if (!pm.sliding)
            return;

        if (!pm.crouchHeld)
        {
            StopSlide();
        }
        else if (pm.wallRunning || pm.activeGrapple)
        {
            StopSlide();
        }
        else if (!pm.dashing)
        {
            SlidingMovement();
        }
    }

    private void StartSlide()
    {
        pm.sliding = true;
        animator.SetBool("Slide", true);

        if (!pm.IsGrounded)
        {
            rb.AddForce(Vector3.down * 5f,
                ForceMode.Impulse);
        }
    }

    private void SlidingMovement()
    {
        // On slopes, allow gravity to control the slide
        if (pm.IsGrounded && pm.OnSlope())
        {
            return;
        }

        // Get horizontal velocity
        Vector3 flatVelocity = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z);

        float currentSpeed = flatVelocity.magnitude;

        // Only reduce speed on flat ground
        if (pm.IsGrounded)
        {
            currentSpeed -=
                slideDeceleration * Time.fixedDeltaTime;

            // Stop when moving too slowly on flat ground
            if (currentSpeed <= minSlideSpeed)
            {
                StopSlide();
                return;
            }
        }

        // Keep the original direction
        Vector3 newVelocity =
            flatVelocity.normalized * currentSpeed;

        // Preserve vertical movement
        rb.linearVelocity = new Vector3(
            newVelocity.x,
            rb.linearVelocity.y,
            newVelocity.z);
    }

    private void StopSlide()
    {
        pm.sliding = false;

        animator.SetBool("Slide", false);
        
    }
}