using UnityEngine;

// changes the camera view based on player speed
public class CameraEffects : MonoBehaviour
{
    // player and camera references
    public Rigidbody playerRb;
    public Camera playerCamera;
    public PlayerMovement pm;

    // settings for the camera field of view
    public float grappleFOVBonus = 5f;
    public float dashFOVBonus = 10f;
    public float minFOV = 75f;
    public float maxFOV = 105f;
    public float maxSpeed = 40f;
    public float smoothSpeed = 5f;

    // update the camera view every frame
    private void Update()
    {
        // get horizontal player speed
        Vector3 velocity = playerRb.linearVelocity;
        velocity.y = 0f;

        float speed = velocity.magnitude;

        // calculate the field of view based on speed
        float targetFOV = Mathf.Lerp(
            minFOV,
            maxFOV,
            speed / maxSpeed);

        // smoothly change the camera field of view
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFOV,
            Time.deltaTime * smoothSpeed);

        // add the dash bonus to the target view
        if (pm.dashing)
        {
            targetFOV += dashFOVBonus;
        }

        // add the grapple bonus to the target view
        else if (pm.activeGrapple)
        {
            targetFOV += grappleFOVBonus;
        }
    }
}
