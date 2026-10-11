using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem; // NEW

public class Sliding : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    public Transform playerObj;
    private Rigidbody rb;
    private PlayerMovement pm;

    [Header("Sliding")]
    public float maxSlideTime;
    public float slideForce;
    private float slideTimer;

    //public float slideYScale;
    //private float startYScale;

    // (Input header removed - slide uses the same "Crouch" action as PlayerMovement,
    //  and movement input is read from pm.moveInput)

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();

        //startYScale = playerObj.localScale.y;
    }

    // PlayerInput (Send Messages) calls OnCrouch on EVERY script on this
    // GameObject that has it, so this runs alongside the one in PlayerMovement.
    public void OnCrouch(InputValue value)
    {
        if (value.isPressed && pm.moveInput != Vector2.zero && pm.sprintHeld)
        {
            // start sliding only if the player is moving
            //if (pm.moveInput != Vector2.zero)
            StartSlide();
        }
        //else
        //{
        //    //if (pm.sliding)
        //        StopSlide();
        //}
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

        //playerObj.localScale = new Vector3(playerObj.localScale.x, slideYScale, playerObj.localScale.z);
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

        //playerObj.localScale = new Vector3(playerObj.localScale.x, startYScale, playerObj.localScale.z);
    }
}