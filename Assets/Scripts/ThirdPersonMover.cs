using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonMover : MonoBehaviour
{
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float rotationSpeed = 12f;
    [SerializeField] float gravity = -20f;
    [SerializeField] Transform cameraTransform;

    CharacterController controller;
    Vector2 moveInput;
    float verticalVelocity;

    public float HorizontalSpeed
    {
        get
        {
            if (controller == null)
            {
                return 0f;
            }

            Vector3 velocity = controller.velocity;
            velocity.y = 0f;
            return velocity.magnitude;
        }
    }

    public float MoveSpeed => moveSpeed;

    public float AnimationBlendSpeed
    {
        get
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                return Mathf.Clamp01(moveInput.magnitude);
            }

            if (moveSpeed <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(HorizontalSpeed / moveSpeed);
        }
    }

    public void SetMoveInput(Vector2 input)
    {
        moveInput = Vector2.ClampMagnitude(input, 1f);
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    void Update()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        Vector2 keyboardInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical"));

        if (keyboardInput.sqrMagnitude > moveInput.sqrMagnitude)
        {
            moveInput = keyboardInput;
        }

        Vector3 moveDirection = Vector3.zero;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            if (cameraTransform != null)
            {
                Vector3 camForward = cameraTransform.forward;
                Vector3 camRight = cameraTransform.right;
                camForward.y = 0f;
                camRight.y = 0f;
                camForward.Normalize();
                camRight.Normalize();

                moveDirection = (camForward * moveInput.y + camRight * moveInput.x).normalized;
            }
            else
            {
                moveDirection = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
            }
        }

        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDirection * moveSpeed;
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (moveDirection.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }
}
