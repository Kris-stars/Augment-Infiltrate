using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// controls camera rotation and wall run tilt
public class PlayerCamInput : MonoBehaviour
{
    [Header("Wall Run Camera Tilt")]
    public PlayerMovement pm;
    public WallRunning wr;

    public float tiltAmount = 15f;
    public float tiltSpeed = 5f;

    private float currentTilt;

    [Header("Sensitivity")]
    public float sensX = 12f;
    public float sensY = 12f;

    [Header("References")]
    public Transform orientation;       // player orientation reference
    public PlayerInput playerInput;     // player input reference

    private InputAction lookAction;
    private float xRotation;
    private float yRotation;

    // lock the mouse and get the look input
    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // get the look input action
        lookAction = playerInput.actions["Look"];
    }

    // update camera rotation from mouse input
    private void Update()
    {
        // read mouse movement for this frame
        Vector2 look = lookAction.ReadValue<Vector2>();

        // apply mouse sensitivity
        float mouseX = look.x * sensX * 0.01f;
        float mouseY = look.y * sensY * 0.01f;

        // update horizontal and vertical rotation
        yRotation += mouseX;
        xRotation -= mouseY;

        // can't look more than straight up / straight down
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        float targetTilt = 0f;

        // tilt the camera while wall running
        if (pm.wallRunning)
        {
            if (wr.wallRight)
            {
                targetTilt = tiltAmount;
            }
            else if (wr.wallLeft)
            {
                targetTilt = -tiltAmount;
            }
        }

        // smoothly change the camera tilt
        currentTilt = Mathf.Lerp(
            currentTilt,
            targetTilt,
            Time.deltaTime * tiltSpeed);

        // rotate the camera
        transform.rotation = Quaternion.Euler(
            xRotation, yRotation, currentTilt);

        // rotate the player orientation horizontally
        orientation.rotation = Quaternion.Euler(0, yRotation, 0);
    }
}
