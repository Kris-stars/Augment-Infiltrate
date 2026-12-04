using UnityEngine;

public class CameraEffects : MonoBehaviour
{
    public Rigidbody playerRb;
    public Camera playerCamera;
    public PlayerMovement pm;

    public float grappleFOVBonus = 5f;
    public float dashFOVBonus = 10f;
    public float minFOV = 75f;
    public float maxFOV = 105f;
    public float maxSpeed = 40f;
    public float smoothSpeed = 5f;

    private void Update()
    {
        // Get horizontal player speed
        Vector3 velocity = playerRb.linearVelocity;
        velocity.y = 0f;

        float speed = velocity.magnitude;

        // Calculate FOV based on speed
        float targetFOV = Mathf.Lerp(
            minFOV,
            maxFOV,
            speed / maxSpeed);

        // Smoothly change the camera FOV
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            Time.deltaTime * smoothSpeed);

        if (pm.dashing)
        {
            targetFOV += dashFOVBonus;
        }

        else if (pm.activeGrapple)
        {
            targetFOV += grappleFOVBonus;
        }
    }
}
