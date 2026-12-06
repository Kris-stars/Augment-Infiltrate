using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// controls sliding movement effects and sound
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


    [Header("Sliding Audio")]
    public AudioSource slideAudio;

    // get the player components
    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        animator = GetComponent<Animator>();

    }

    // play or stop the sliding particles and sound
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
        SlidingSound();
    }

    // start sliding when crouch is pressed at enough speed
    public void OnCrouch(InputValue value)
    {
        if (pm.sliding || pm.wallRunning || pm.activeGrapple)
        {
            return;
        }

        // get the horizontal player speed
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

    // check if sliding should start or stop
    private void FixedUpdate()
    {
        // start sliding on a steep slope when crouching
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

        // stop here if the player is not sliding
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

    // start sliding and play the animation
    private void StartSlide()
    {
        pm.sliding = true;

        animator.SetBool("Slide", true);

        // push the player down if sliding in the air
        if (!pm.IsGrounded && !pm.dashing)
        {
            rb.AddForce(Vector3.down * 5f,
                ForceMode.Impulse);
        }
    }

    // slow down the player while sliding on flat ground
    private void SlidingMovement()
    {
        // on slopes, allow gravity to control the slide
        if (!pm.IsGrounded || pm.OnSlope())
            return;

        Vector3 flatVelocity = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z);

        float currentSpeed = flatVelocity.magnitude;

        // reduce the speed over time
        currentSpeed -= slideDeceleration
            * Time.fixedDeltaTime;

        // stop sliding when the speed is too low
        if (currentSpeed <= minSlideSpeed)
        {
            StopSlide();
            return;
        }

        // apply the new horizontal speed
        Vector3 newVelocity =
            flatVelocity.normalized * currentSpeed;

        rb.linearVelocity = new Vector3(
            newVelocity.x,
            rb.linearVelocity.y,
            newVelocity.z);
    }

    // stop sliding and its animation
    public void StopSlide()
    {
        pm.sliding = false;

        animator.SetBool("Slide", false);

    }

    // play the slide sound only while sliding on the ground
    private void SlidingSound()
    {
        if (pm.sliding && pm.IsGrounded && !pm.dashing)
        {
            if (!slideAudio.isPlaying)
            {
                slideAudio.Play();
            }
        }
        else
        {
            if (slideAudio.isPlaying)
            {
                slideAudio.Stop();
            }
        }
    }
}