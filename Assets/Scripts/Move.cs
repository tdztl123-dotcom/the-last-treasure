using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Move : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 5f;

    public InputAction move;
    public InputAction jump;

    public Transform groundCheck;
    public float groundRadius = 0.2f;
    public LayerMask groundLayer;
    public Transform characterModel;
    public float turnSpeed = 540f;
    public float modelYawOffset = 180f;
    private Rigidbody rb;
    internal Transform MovementReference { get; set; }
    private bool jumpRequested;
    private bool jumpLeavingGround;
    public Animator animator;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (animator == null || characterModel == null)
        {
            Debug.LogError("Move: assign Animator and Character Model in the Inspector.", this);
            enabled = false;
            return;
        }

        // This model's animated body faces local -Z instead of local +Z.
        characterModel.rotation = transform.rotation * Quaternion.Euler(0f, modelYawOffset, 0f);
    }

    private void OnEnable()
    {
        move.Enable();
        jump.Enable();
    }

    private void OnDisable()
    {
        move.Disable();
        jump.Disable();
        jumpRequested = false;
        jumpLeavingGround = false;
    }

    private void Update()
    {
        if (jump.WasPressedThisFrame())
            jumpRequested = true;
    }

    private void FixedUpdate()
    {
        ha_movePosition();
        ha_jumpF();

    }

    public void ha_movePosition()
    {
        Vector2 position = move.ReadValue<Vector2>();
        Vector3 movement = new Vector3(position.x, 0f, position.y);
        movement = Vector3.ClampMagnitude(movement, 1f);
        if (MovementReference != null)
        {
            // Use the orbit heading on the ground plane so camera pitch never affects movement.
            var heading = Quaternion.Euler(0f, MovementReference.eulerAngles.y, 0f);
            movement = heading * movement;
        }

        // The Rigidbody is dynamic: control horizontal speed and preserve gravity/jump.
        Vector3 velocity = rb.linearVelocity;
        velocity.x = movement.x * speed;
        velocity.z = movement.z * speed;
        rb.linearVelocity = velocity;

        bool isMoving = movement.magnitude > 0.1f;
        animator.SetBool("isMoving", isMoving);
        if(isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement)
                * Quaternion.Euler(0f, modelYawOffset, 0f);
            characterModel.rotation = Quaternion.RotateTowards(
                characterModel.rotation,
                targetRotation,
                turnSpeed * Time.fixedDeltaTime
            );
        }
    }
    public void ha_jumpF()
    {
        bool isGrounded = groundCheck != null &&
          Physics.CheckSphere(
              groundCheck.position,
              groundRadius,
              groundLayer,
              QueryTriggerInteraction.Ignore
          );
        // The sphere can still overlap the floor for a few frames after a jump.
        // Normal uphill movement also has positive vertical velocity.
        if (!isGrounded || rb.linearVelocity.y <= 0.1f)
            jumpLeavingGround = false;

        isGrounded &= !jumpLeavingGround;
        if (jumpRequested && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpLeavingGround = true;
            isGrounded = false;
        }
        
        animator.SetBool("isGrounded", isGrounded);

       
        jumpRequested = false;


    }
}
