using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// moves the camera and adds head bob
public class MoveCam : MonoBehaviour
{
    public Transform cameraPosition;
    public PlayerMovement pm;

    [Header("Camera Bob")]
    public float bobAmount = 0.04f;
    public float walkBobSpeed = 8f;
    public float sprintBobSpeed = 14f;

    private float bobTimer;

    // update camera position after movement
    void LateUpdate()
    {
        Vector3 position = cameraPosition.position;

        // only bob when walking or sprinting
        if (pm.IsGrounded &&
            pm.moveInput != Vector2.zero &&
            (pm.state == PlayerMovement.MovementState.walking ||
             pm.state == PlayerMovement.MovementState.sprinting))
        {
            // choose the bob speed
            float bobSpeed = walkBobSpeed;

            if (pm.sprintHeld)
            {
                bobSpeed = sprintBobSpeed;
            }

            // update the bob timer and camera height
            bobTimer += Time.deltaTime * bobSpeed;

            position.y += Mathf.Sin(bobTimer) * bobAmount;
        }
        else
        {
            // reset the bob when not moving
            bobTimer = 0f;
        }

        // apply the camera position
        transform.position = position;
    }
}
