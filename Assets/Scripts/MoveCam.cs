using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveCam : MonoBehaviour
{
    public Transform cameraPosition;
    public PlayerMovement pm;

    [Header("Camera Bob")]
    public float bobAmount = 0.04f;
    public float walkBobSpeed = 8f;
    public float sprintBobSpeed = 14f;

    private float bobTimer;

    void LateUpdate()
    {
        Vector3 position = cameraPosition.position;

        // Only bob when walking or sprinting
        if (pm.IsGrounded &&
            pm.moveInput != Vector2.zero &&
            (pm.state == PlayerMovement.MovementState.walking ||
             pm.state == PlayerMovement.MovementState.sprinting))
        {
            float bobSpeed = walkBobSpeed;

            if (pm.sprintHeld)
            {
                bobSpeed = sprintBobSpeed;
            }

            bobTimer += Time.deltaTime * bobSpeed;

            position.y += Mathf.Sin(bobTimer) * bobAmount;
        }
        else
        {
            bobTimer = 0f;
        }

        transform.position = position;
    }
}
