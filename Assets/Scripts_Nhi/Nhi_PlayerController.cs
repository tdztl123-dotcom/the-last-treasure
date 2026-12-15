
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Nhi_PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    public float turnSpeed = 1080f;

    [Header("Camera")]
    [SerializeField] private Camera movementCamera = null;

    public Camera ViewCamera => movementCamera && movementCamera.isActiveAndEnabled
        ? movementCamera
        : Camera.main;

    [Header("Input Actions")]
    public InputAction MoveAction;
    public InputAction jumpAction;

    [Header("Jump")]
    public float jumpForce = 5f;
    public float gravityModifier = 2f;
    public bool isOnGround = false;

    [Header("Jump - cam giac that")]
    [Tooltip("Van nhay duoc trong khoang nay sau khi vua buoc khoi mep (giay)")]
    [Min(0f)] public float coyoteTime = 0.12f;
    [Tooltip("Roi xuong nhanh hon luc bay len (nang nhu nguoi that)")]
    [Min(1f)] public float fallGravityMultiplier = 1.5f;
    [Tooltip("Tha phim nhay som thi nhay thap (nhan nhe = nhay ngan)")]
    [Min(1f)] public float lowJumpGravityMultiplier = 2.2f;
    [Tooltip("Gan dinh cu nhay, trong luc nhe di de co cam giac lo lung mot chut")]
    [Range(0.3f, 1f)] public float apexGravityMultiplier = 0.7f;
    [Tooltip("Gia toc tren mat dat (m/s2): cao = phan hoi nhanh")]
    [Min(1f)] public float groundAcceleration = 45f;
    [Tooltip("Gia toc tren khong (m/s2): thap = giu quan tinh khi dang bay")]
    [Min(0f)] public float airAcceleration = 12f;
    [Tooltip("Toc do roi toi da (m/s)")]
    [Min(1f)] public float maxFallSpeed = 20f;
    [Tooltip("Roi nhanh hon muc nay (m/s) thi tiep dat bi khung lai mot chut")]
    [Min(0f)] public float hardLandingSpeed = 7f;

    [Header("Gioi han ban do")]
    [Tooltip("Khong cho Player di ra khoi Terrain (cach mep bay nhieu met)")]
    public bool stayInsideTerrain = true;
    [Min(0f)] public float terrainEdgePadding = 0.5f;

    [Header("Animation")]
    public Animator animator;

    /// <summary>Huong di chuyen (the gioi) do che do demo tu choi dieu khien. Zero = khong dung.</summary>
    [System.NonSerialized] public Vector3 AutoMove;

    /// <summary>Khoa di chuyen / nhay toi thoi diem nay (vd luc dang cui nhat chia khoa).</summary>
    [System.NonSerialized] public float MovementLockedUntil;

    public bool IsMovementLocked => Time.time < MovementLockedUntil;

    /// <summary>Dung yen trong <paramref name="seconds"/> giay (de animation chay het).</summary>
    /// <summary>Nhay giong nhu bam phim nhay (dung cho che do demo).</summary>
    public void RequestJump()
    {
        jumpRequestedUntil = Time.time + JumpBufferSeconds;
        jumpHeldUntil = Time.time + 0.6f; // demo: giu phim de nhay du cao
    }

    public void LockMovement(float seconds) =>
        MovementLockedUntil = Mathf.Max(MovementLockedUntil, Time.time + seconds);

    private Rigidbody playerRb;
    private Nhi_Health playerHealth;
    private float moveAmount;
    private Vector3? moveTarget;
    private const float TargetTolerance = 0.15f;
    private const float JumpBufferSeconds = 0.12f;
    private float jumpRequestedUntil = float.NegativeInfinity;

    private bool hasSpeed;
    private bool hasJumping;
    private bool hasGrounded;

    private readonly HashSet<Collider> groundContacts = new();
    private Vector3 cameraForward = Vector3.forward;
    private float groundedUntil;
    private float ignoreGroundUntil;

    private bool jumpHeld;
    private float jumpHeldUntil = float.NegativeInfinity;
    private float lastGroundedTime = float.NegativeInfinity;
    private bool wasOnGround;
    private float airMinVerticalSpeed;
    private float landingSlowUntil;
    private Terrain boundsTerrain;

    void Awake()
    {
        playerRb = GetComponent<Rigidbody>();

        playerRb.isKinematic = false;
        playerRb.useGravity = true;
        playerRb.interpolation = RigidbodyInterpolation.Interpolate;
        playerRb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        isOnGround = false;

        cameraForward = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Vector3.forward;

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;

            foreach (AnimatorControllerParameter parameter
                     in animator.parameters)
            {
                if (parameter.name == "Speed" &&
                    parameter.type ==
                    AnimatorControllerParameterType.Float)
                {
                    hasSpeed = true;
                }

                if (parameter.name == "IsGrounded" &&
                    parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasGrounded = true;
                }

                if (parameter.name == "IsJumping" &&
                    parameter.type ==
                    AnimatorControllerParameterType.Bool)
                {
                    hasJumping = true;
                }
            }
        }

        playerHealth = GetComponent<Nhi_Health>();
        if (!playerHealth)
            playerHealth = gameObject.AddComponent<Nhi_Health>();
        playerHealth.IsPlayer = true;
        // Keep the player balance explicit even if an older prefab/scene value
        // was serialized differently: Player always starts at 100 HP.
        playerHealth.maxHealth = 100;
        playerHealth.ResetHealth();

    }

    void OnEnable()
    {
        MoveAction?.Enable();
        jumpAction?.Enable();
    }

    void Update()
    {
      
        ReadMouseTarget();

        bool jumpPressed = jumpAction != null && jumpAction.bindings.Count > 0
            ? jumpAction.WasPressedThisFrame()
            : Keyboard.current?.spaceKey.wasPressedThisFrame == true;
        if (jumpPressed)
            jumpRequestedUntil = Time.time + JumpBufferSeconds;

        bool jumpDown = jumpAction != null && jumpAction.bindings.Count > 0 && jumpAction.enabled
            ? jumpAction.IsPressed()
            : Keyboard.current?.spaceKey.isPressed == true;
        jumpHeld = jumpDown || Keyboard.current?.spaceKey.isPressed == true || Time.time < jumpHeldUntil;

        // CAP NHAT ANIMATION
        UpdateAnimation();
        UpdateFootsteps();
    }

    private float stepTimer;

    /// <summary>Tieng buoc chan khi dang di tren mat dat.</summary>
    private void UpdateFootsteps()
    {
        bool walking = isOnGround && moveAmount > 0.1f && !IsMovementLocked && Time.timeScale > 0f;
        if (!walking)
        {
            stepTimer = 0.12f; // buoc dau tien vang len ngay sau khi bat dau di
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer > 0f)
            return;

        Nhi_Sfx.Play(Nhi_Sfx.Sound.Step);
        stepTimer = Nhi_Sfx.StepInterval / Mathf.Clamp(moveAmount, 0.5f, 1f);
    }

    private void ReadMouseTarget()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.middleButton.wasPressedThisFrame ||
            Cursor.lockState != CursorLockMode.Locked)
            return;

        Camera view = ViewCamera;
        if (!view)
            return;

        Vector2 screenPosition = view.pixelRect.center;
        Ray ray = view.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, view.farClipPlane, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) &&
            hit.rigidbody != playerRb && hit.normal.y > .5f)
        {
            moveTarget = hit.point;
        }
    }

    private Vector2 ReadMovement()
    {
        var keys = Keyboard.current;
        if (keys != null)
        {
            // Read the four keys directly so movement still works when the
            // serialized embedded InputAction has not been enabled by Unity.
            Vector2 keyboardInput = new Vector2(
                (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f),
                (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));

            if (keyboardInput.sqrMagnitude > 0f)
                return Vector2.ClampMagnitude(keyboardInput, 1f);
        }

        if (MoveAction != null && MoveAction.enabled && MoveAction.bindings.Count > 0)
            return Vector2.ClampMagnitude(MoveAction.ReadValue<Vector2>(), 1f);

        return Vector2.zero;
    }

    void FixedUpdate()
    {
        RefreshGroundState();

        if (IsMovementLocked)
        {
            // Dang chay animation (nhat chia khoa): dung yen, chi giu trong luc.
            moveTarget = null;
            moveAmount = 0f;
            jumpRequestedUntil = float.NegativeInfinity;
            playerRb.angularVelocity = Vector3.zero;
            playerRb.linearVelocity = new Vector3(0f, playerRb.linearVelocity.y, 0f);
            return;
        }

        Vector2 input = Vector2.ClampMagnitude(ReadMovement(), 1f);
        if (input.sqrMagnitude < .01f)
            input = Vector2.zero;
        Camera view = ViewCamera;
        if (view)
        {
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            if (forward.sqrMagnitude > .001f)
                cameraForward = forward.normalized;
        }

        Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward);
        Vector3 direction = cameraRight * input.x + cameraForward * input.y;
        bool autoMoving = input == Vector2.zero && AutoMove.sqrMagnitude > 0.0001f;
        if (autoMoving)
            direction = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(AutoMove, Vector3.up), 1f);
        if (input != Vector2.zero || autoMoving)
        {
            moveTarget = null;
        }
        else if (moveTarget.HasValue)
        {
            Vector3 offset = Vector3.ProjectOnPlane(moveTarget.Value - playerRb.position, Vector3.up);
            float distance = offset.magnitude;
            if (distance <= TargetTolerance)
                moveTarget = null;
            else if (speed > 0f)
                direction = Vector3.ClampMagnitude(offset / (speed * Time.fixedDeltaTime), 1f);
        }

        moveAmount = direction.magnitude;
        playerRb.angularVelocity = Vector3.zero;
        Vector3 facingDirection = input != Vector2.zero || autoMoving ? direction : cameraForward;
        Quaternion facing = Quaternion.LookRotation(facingDirection, Vector3.up);
        playerRb.MoveRotation(Quaternion.RotateTowards(playerRb.rotation, facing, turnSpeed * Time.fixedDeltaTime));

        UpdateLanding();

        // Coyote time: vua buoc khoi mep van nhay duoc.
        bool canJump = isOnGround || Time.fixedTime - lastGroundedTime <= coyoteTime;
        bool launch = canJump && Time.fixedTime <= jumpRequestedUntil;

        // Di chuyen co gia toc: tren mat dat phan hoi nhanh, tren khong giu quan tinh.
        Vector3 current = playerRb.linearVelocity;
        Vector3 horizontal = new(current.x, 0f, current.z);
        float slow = Time.fixedTime < landingSlowUntil ? 0.45f : 1f;
        Vector3 targetHorizontal = direction * speed * slow;
        float acceleration = isOnGround ? groundAcceleration : airAcceleration;
        horizontal = Vector3.MoveTowards(horizontal, targetHorizontal, acceleration * Time.fixedDeltaTime);
        float vertical = launch ? 0f : Mathf.Max(current.y, -maxFallSpeed);
        playerRb.linearVelocity = new Vector3(horizontal.x, vertical, horizontal.z);

        if (launch)
        {
            jumpRequestedUntil = float.NegativeInfinity;
            lastGroundedTime = float.NegativeInfinity;
            groundContacts.Clear();
            groundedUntil = 0f;
            ignoreGroundUntil = Time.fixedTime + .12f;
            isOnGround = false;
            wasOnGround = false;
            airMinVerticalSpeed = 0f;
            playerRb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            Nhi_Sfx.Play(Nhi_Sfx.Sound.Jump);
        }

        ApplyGravity(launch);
        KeepInsideTerrain();
    }

    /// <summary>
    /// Trong luc theo pha nhay (do cao toi da giu nguyen nhu cu khi giu phim):
    ///  - bay len + giu phim: gravityModifier (nhu truoc)
    ///  - gan dinh: nhe hon (lo lung mot chut)
    ///  - tha phim som: nang hon => nhay thap
    ///  - roi xuong: nang hon => roi nhanh, chac
    /// </summary>
    private void ApplyGravity(bool justLaunched)
    {
        if (isOnGround && !justLaunched)
        {
            if (gravityModifier > 1f)
                playerRb.AddForce(Physics.gravity * (gravityModifier - 1f), ForceMode.Acceleration);
            return;
        }

        float vy = playerRb.linearVelocity.y;
        float multiplier = 1f;
        if (justLaunched)
            multiplier = 1f;
        else if (vy < 0f)
            multiplier = fallGravityMultiplier;
        else if (!jumpHeld)
            multiplier = lowJumpGravityMultiplier;
        else if (vy < 1.2f)
            multiplier = apexGravityMultiplier;

        float total = Mathf.Max(1f, gravityModifier) * multiplier;
        playerRb.AddForce(Physics.gravity * (total - 1f), ForceMode.Acceleration);
    }

    /// <summary>Tiep dat: tieng chan, roi manh thi khung lai mot chut.</summary>
    private void UpdateLanding()
    {
        if (isOnGround)
        {
            lastGroundedTime = Time.fixedTime;
            if (!wasOnGround)
            {
                if (airMinVerticalSpeed < -2.5f)
                    Nhi_Sfx.Play(Nhi_Sfx.Sound.Step);
                if (airMinVerticalSpeed < -hardLandingSpeed)
                    landingSlowUntil = Time.fixedTime + 0.15f;
            }
            airMinVerticalSpeed = 0f;
        }
        else
        {
            airMinVerticalSpeed = Mathf.Min(airMinVerticalSpeed, playerRb.linearVelocity.y);
        }
        wasOnGround = isOnGround;
    }

    /// <summary>Giu Player trong pham vi Terrain (khong di ra doi / ra ngoai ban do).</summary>
    private void KeepInsideTerrain()
    {
        if (!stayInsideTerrain)
            return;
        if (!boundsTerrain)
            boundsTerrain = Terrain.activeTerrain;
        if (!boundsTerrain || !boundsTerrain.terrainData)
            return;

        Vector3 min = boundsTerrain.transform.position;
        Vector3 max = min + boundsTerrain.terrainData.size;
        Vector3 position = playerRb.position;
        Vector3 clamped = new(
            Mathf.Clamp(position.x, min.x + terrainEdgePadding, max.x - terrainEdgePadding),
            position.y,
            Mathf.Clamp(position.z, min.z + terrainEdgePadding, max.z - terrainEdgePadding));
        if (clamped == position)
            return;

        playerRb.position = clamped;
        Vector3 velocity = playerRb.linearVelocity;
        if (!Mathf.Approximately(clamped.x, position.x))
            velocity.x = 0f;
        if (!Mathf.Approximately(clamped.z, position.z))
            velocity.z = 0f;
        playerRb.linearVelocity = velocity;
    }

    void UpdateAnimation()
    {
        if (animator == null)
            return;

        // Player translation is controlled by Rigidbody movement. Keep root
        // motion disabled so imported clips cannot move the Player root.
        animator.applyRootMotion = false;

        // IDLE / WALK
        // Phat Walk khi co di chuyen
        if (hasSpeed)
        {
            animator.SetFloat(
                "Speed",
                moveAmount
            );
        }

        if (hasGrounded)
            animator.SetBool("IsGrounded", isOnGround);

        // JUMPING
        if (hasJumping)
        {
            animator.SetBool(
                "IsJumping",
                !isOnGround
            );
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        CheckGround(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        CheckGround(collision);
    }

    void OnCollisionExit(Collision collision)
    {
        groundContacts.Remove(collision.collider);
        RefreshGroundState();
    }

    void CheckGround(Collision collision)
    {
        bool supported = false;
        for (int index = 0; index < collision.contactCount; index++)
        {
            if (collision.GetContact(index).normal.y > .5f)
            {
                supported = true;
                break;
            }
        }

        if (supported && Time.fixedTime >= ignoreGroundUntil)
        {
            groundedUntil = Time.fixedTime + .10f;
            groundContacts.Add(collision.collider);
        }
        else
            groundContacts.Remove(collision.collider);
        RefreshGroundState();
    }

    private void RefreshGroundState()
    {
        isOnGround = Time.fixedTime >= ignoreGroundUntil &&
            (groundContacts.Count > 0 || Time.fixedTime < groundedUntil);
    }

    void OnDisable()
    {
        moveAmount = 0f;
        moveTarget = null;
        jumpRequestedUntil = float.NegativeInfinity;
        groundContacts.Clear();
        isOnGround = false;
        MoveAction?.Disable();
        jumpAction?.Disable();
    }
}






