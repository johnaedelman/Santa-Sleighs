using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{   
    public int lives = 3;
    [Header("Speeds")]
    public float walkSpeed = 3f;
    public float sprintSpeed = 5.5f;
    public float crouchSpeed = 1.5f;
    public float acceleration = 12f;      // higher = snappier, lower = heavier
    public float gravity = -9.81f;

    [Header("Crouch")]
    public float crouchHeight = 1.0f;
    public float crouchTransitionSpeed = 5f;

    [Header("Look")]
    public Transform cameraTransform;
    public float lookSensitivity = 0.1f;
    public float maxLookAngle = 85f;

    // Other scripts can read these later (footprints, footstep sounds, elf AI hearing)
    public bool IsCrouching { get; private set; }
    public bool IsSprinting { get; private set; }
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public bool IsGrounded => controller.isGrounded;

    CharacterController controller;
    InputAction moveAction, lookAction, sprintAction, crouchAction;

    Vector3 horizontalVelocity;
    float verticalVelocity;
    float pitch;
    float standHeight, standCenterY, standCameraY;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        moveAction   = InputSystem.actions.FindAction("Player/Move");
        lookAction   = InputSystem.actions.FindAction("Player/Look");
        sprintAction = InputSystem.actions.FindAction("Player/Sprint");
        crouchAction = InputSystem.actions.FindAction("Player/Crouch");

        // Remember standing values so crouch can return to them
        standHeight  = controller.height;
        standCenterY = controller.center.y;
        standCameraY = cameraTransform.localPosition.y;
    }

    //void OnEnable()  { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    //void OnDisable() { Cursor.lockState = CursorLockMode.None;   Cursor.visible = true;  }

    void Update()
    {
        HandleLook();
        HandleCrouch();
        HandleMovement();
    }

    void HandleLook()
    {
        // Mouse delta is already per-frame: don't multiply by deltaTime
        Vector2 look = lookAction.ReadValue<Vector2>() * lookSensitivity;
        transform.Rotate(Vector3.up * look.x);
        pitch = Mathf.Clamp(pitch - look.y, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void HandleCrouch()
    {
        if (crouchAction.IsPressed())
            IsCrouching = true;
        else if (IsCrouching && !CeilingAbove())
            IsCrouching = false;   // only stand up if there's room

        float targetHeight = IsCrouching ? crouchHeight : standHeight;
        float newHeight = Mathf.MoveTowards(controller.height, targetHeight,
                                            crouchTransitionSpeed * Time.deltaTime);
        float shrink = standHeight - newHeight;

        // Shrink from the top so the feet stay planted
        controller.height = newHeight;
        controller.center = new Vector3(controller.center.x, standCenterY - shrink / 2f, controller.center.z);

        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = standCameraY - shrink;
        cameraTransform.localPosition = camPos;
    }

    bool CeilingAbove()
    {
        Vector3 top = transform.TransformPoint(controller.center)
                    + Vector3.up * (controller.height / 2f - controller.radius);
        float distance = standHeight - controller.height + 0.05f;
        return Physics.SphereCast(top, controller.radius * 0.9f, Vector3.up, out _,
                                  distance, ~0, QueryTriggerInteraction.Ignore);
    }

    void HandleMovement()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();

        // Sprint only when moving forward and not crouched
        IsSprinting = sprintAction.IsPressed() && !IsCrouching && input.y > 0.1f;
        float targetSpeed = IsCrouching ? crouchSpeed : IsSprinting ? sprintSpeed : walkSpeed;

        Vector3 wishDir = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);

        // Ease toward target velocity instead of snapping (feels heavier, better for horror)
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wishDir * targetSpeed,
                                                 acceleration * Time.deltaTime);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;           // keeps isGrounded reliable on slopes
        verticalVelocity += gravity * Time.deltaTime;

        controller.Move((horizontalVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Elf"))
        {
            --lives;
            if (lives == 0)
            {
                SceneManager.LoadScene("MainMenu");
                Destroy(gameObject);
            }
        }
    }
}