using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
    public Transform orientation;       // the "Orientation" object on your player
    public PlayerInput playerInput;     // drag the player (the object with PlayerInput) here

    private InputAction lookAction;
    private float xRotation;
    private float yRotation;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // finds the "Look" action in your Input Actions asset
        lookAction = playerInput.actions["Look"];
    }

    private void Update()
    {
        // mouse delta is already "per frame", so do NOT multiply by Time.deltaTime
        Vector2 look = lookAction.ReadValue<Vector2>();

        float mouseX = look.x * sensX * 0.01f;
        float mouseY = look.y * sensY * 0.01f;

        yRotation += mouseX;
        xRotation -= mouseY;

        // can't look more than straight up / straight down
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        float targetTilt = 0f;

        // Tilt the camera while wall running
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

        // Smoothly change the camera tilt
        currentTilt = Mathf.Lerp(
            currentTilt,
            targetTilt,
            Time.deltaTime * tiltSpeed);

        // Rotate the camera
        transform.rotation = Quaternion.Euler(
            xRotation, yRotation, currentTilt);

        orientation.rotation = Quaternion.Euler(0, yRotation, 0);
    }
}
