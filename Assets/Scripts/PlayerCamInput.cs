using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamInput : MonoBehaviour
{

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

        // rotate camera and orientation
        transform.rotation = Quaternion.Euler(xRotation, yRotation, 0);
        orientation.rotation = Quaternion.Euler(0, yRotation, 0);
    }
}
