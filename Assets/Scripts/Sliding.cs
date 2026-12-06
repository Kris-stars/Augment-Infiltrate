using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; 

public class Sliding : MonoBehaviour
{
    private Rigidbody rb;
    private PlayerMovement pm;
    Animator animator;

    public ParticleSystem slideParticles;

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

    private void Update()
    {
        if (pm.sliding && pm.IsGrounded && !pm.dashing)
        {
            if (!slideParticles.isPlaying)
            {
                slideParticles.Play();
            }
        }
        else
        {
            if (slideParticles.isPlaying)
            {
                slideParticles.Stop();
            }
        }
    }

    public void OnCrouch(InputValue value)
    {
        if (pm.sliding || pm.wallRunning || pm.activeGrapple)
        {
            return;
        }

        Vector3 flatVelocity = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z);

        float currentSpeed = flatVelocity.magnitude;

        if (value.isPressed &&
            currentSpeed > minSlideSpeed)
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

        if (!pm.IsGrounded && !pm.dashing)
        {
            rb.AddForce(Vector3.down * 5f,
                ForceMode.Impulse);
        }
    }

    private void SlidingMovement()
    {
        // On slopes, allow gravity to control the slide
        if (!pm.IsGrounded || pm.OnSlope())
            return;

        Vector3 flatVelocity = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z);

        float currentSpeed = flatVelocity.magnitude;

        currentSpeed -= slideDeceleration
            * Time.fixedDeltaTime;

        if (currentSpeed <= minSlideSpeed)
        {
            StopSlide();
            return;
        }

        Vector3 newVelocity =
            flatVelocity.normalized * currentSpeed;

        rb.linearVelocity = new Vector3(
            newVelocity.x,
            rb.linearVelocity.y,
            newVelocity.z);
    }

    public void StopSlide()
    {
        pm.sliding = false;

        animator.SetBool("Slide", false);
        
    }
}