using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the explorer with a CharacterController.
///  - WASD moves relative to the camera (W = away from the camera).
///  - Shift runs, Space jumps, gravity pulls down.
///  - The character turns towards the movement direction with Quaternion.Slerp.
///  - The Animator gets "Speed" (0 idle, 0.5 walk, 1 run) for the blend tree and "Jump".
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Transform cameraTransform;
    public Animator animator;

    [Header("Movement")]
    public float walkSpeed = 2.5f;
    public float runSpeed = 5.5f;
    public float turnSpeed = 10f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    CharacterController controller;
    float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // 1) Read the keys into a 2D input vector.
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1f;
        if (kb.sKey.isPressed) input.y -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        bool running = kb.leftShiftKey.isPressed;

        // 2) Turn the input into a world direction using the camera's forward/right
        //    vectors flattened onto the ground (y = 0).
        Vector3 forward = cameraTransform.forward; forward.y = 0f;
        // In the top-down map view the camera looks straight down, so its forward has no
        // horizontal part. Then the camera's "up" (top of the screen) is used as forward.
        if (forward.sqrMagnitude < 0.01f) { forward = cameraTransform.up; forward.y = 0f; }
        forward.Normalize();
        Vector3 right = cameraTransform.right; right.y = 0f; right.Normalize();
        Vector3 moveDirection = forward * input.y + right * input.x;

        // 3) Rotate towards the movement direction (quaternion interpolation, no Euler angles).
        if (moveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        // 4) Gravity and jumping.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;   // keeps the controller pressed to the ground

        if (controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);   // v = sqrt(2gh)
            if (animator != null) animator.SetTrigger("Jump");
        }
        verticalVelocity += gravity * Time.deltaTime;

        // 5) Move.
        float speed = running ? runSpeed : walkSpeed;
        Vector3 velocity = moveDirection * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // 6) Animation: 0 = idle, 0.5 = walk, 1 = run (smoothed by the dampTime).
        float animationSpeed = input.magnitude * (running ? 1f : 0.5f);
        if (animator != null) animator.SetFloat("Speed", animationSpeed, 0.1f, Time.deltaTime);
    }
}
