using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;
    public float sprintSpeed = 6f;
    public float rotationSpeed = 12f;

    [Header("Jump")]
    public float jumpHeight = 1.5f;
    public float gravity = -20f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float sprintDrain = 20f;
    public float staminaRecovery = 15f;
    public float recoveryDelay = 2f;

    [SerializeField] private float currentStamina;

    [Header("References")]
    public Animator animator;
    public Transform cameraTransform;

    private CharacterController controller;
    private float verticalVelocity;
    private float recoveryTimer;
    private bool exhausted;

    public float StaminaNormalized =>
        maxStamina > 0f ? currentStamina / maxStamina : 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        currentStamina = maxStamina;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        var keyboard = Keyboard.current;

        float x = 0f;
        float z = 0f;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed) x += 1f;
            if (keyboard.wKey.isPressed) z += 1f;
            if (keyboard.sKey.isPressed) z -= 1f;
        }

        // Camera-relative movement
        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;

        if (cameraTransform != null)
        {
            forward = cameraTransform.forward;
            right = cameraTransform.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();
        }

        Vector3 direction = (forward * z + right * x).normalized;
        bool isMoving = direction.sqrMagnitude > 0.01f;

        // Recover from exhaustion at 25% stamina
        if (exhausted && currentStamina >= maxStamina * 0.25f)
            exhausted = false;

        bool wantsToSprint = isMoving &&
            keyboard != null &&
            keyboard.leftShiftKey.isPressed;

        bool isSprinting = wantsToSprint &&
            !exhausted && currentStamina > 0f;

        // Stamina system
        if (isSprinting)
        {
            currentStamina -= sprintDrain * Time.deltaTime;
            recoveryTimer = recoveryDelay;

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                exhausted = true;
                isSprinting = false;
            }
        }
        else
        {
            recoveryTimer -= Time.deltaTime;

            if (recoveryTimer <= 0f)
                currentStamina += staminaRecovery * Time.deltaTime;
        }

        currentStamina = Mathf.Clamp(
            currentStamina, 0f, maxStamina
        );

        float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;

        // Rotate character
        if (isMoving)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                rotationSpeed * Time.deltaTime
            );
        }

        // Jump and gravity
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (controller.isGrounded &&
            keyboard != null &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            if (animator != null && animator.runtimeAnimatorController != null)
                animator.SetTrigger("Jump");
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * currentSpeed;
        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Animation parameters
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsWalking", isMoving);
            animator.SetBool("IsSprinting", isSprinting);
            animator.SetBool("IsGrounded", controller.isGrounded);
        }
    }
}