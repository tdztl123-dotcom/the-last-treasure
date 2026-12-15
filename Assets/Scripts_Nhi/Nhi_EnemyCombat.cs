using UnityEngine;

/// <summary>
/// Cao duoi theo va can Player.
///
/// Di chuyen: Rigidbody KINEMATIC, bam theo mat terrain (Terrain.SampleHeight).
///   - Collider kinematic khong va cham voi collider tinh (cay, da, nha...) va voi
///     cac con cao khac (cung kinematic) => cao di xuyen qua moi vat the.
///   - Player la Rigidbody thuong nen van bi collider cua cao chan lai; cao cung
///     tu dung truoc Player o khoang cach attackRange => khong xuyen qua Player.
/// </summary>
public sealed class Nhi_EnemyCombat : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform player;

    [Header("Movement")]
    [Min(0.1f)] public float moveSpeed = 2.2f;
    [Min(0.1f)] public float chaseDistance = 24f;
    [Min(0.1f)] public float attackRange = 1.8f;
    [Min(0.1f)] public float attackCooldown = 5f;
    // Moi lan cao can tru 10 mau cua Player.
    [Min(1)] public int damage = 10;

    private Rigidbody body;
    private Nhi_Health health;
    private Nhi_Health playerHealth;
    private Terrain terrain;
    private float heightAboveGround;
    private float nextAttackTime;

    // Animator cua model (Nhi_Fox: Speed -> Idle/Walk; trigger Die do Nhi_Health goi).
    private Animator animator;
    private bool hasSpeedParam;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    public void SetTarget(Transform target)
    {
        player = target;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body)
        {
            // Kinematic: khong bi vat ly day / xoay, khong va cham voi vat the tinh.
            body.isKinematic = true;
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        health = GetComponent<Nhi_Health>();
        if (health == null)
            health = gameObject.AddComponent<Nhi_Health>();
        health.maxHealth = 100;
        health.IsPlayer = false;
        health.ResetHealth();

        animator = GetComponentInChildren<Animator>();
        if (animator)
        {
            animator.applyRootMotion = false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                hasSpeedParam |= parameter.nameHash == SpeedHash;
        }
    }

    private void Start()
    {
        if (player == null)
        {
            Nhi_PlayerController controller = FindFirstObjectByType<Nhi_PlayerController>();
            if (controller != null)
                player = controller.transform;
        }

        if (player != null)
            playerHealth = player.GetComponent<Nhi_Health>();

        // Giu nguyen do cao so voi mat dat luc spawn (spawner da dat chan cao cham dat).
        terrain = Terrain.activeTerrain;
        heightAboveGround = terrain ? transform.position.y - GroundHeight(transform.position) : 0f;
    }

    private void FixedUpdate()
    {
        if (player == null || health == null || health.IsDead)
        {
            SetMoving(false);
            return;
        }

        Vector3 position = body ? body.position : transform.position;
        Vector3 horizontal = Vector3.ProjectOnPlane(player.position - position, Vector3.up);
        float distance = horizontal.magnitude;

        // Trong tam duoi (ke ca luc dung sat de can) cao luon quay mat ve Player.
        if (distance <= chaseDistance)
            Face(horizontal);

        bool moving = distance <= chaseDistance && distance > attackRange;
        SetMoving(moving);
        if (moving)
        {
            // Khong buoc qua vach attackRange de khong lan vao Player.
            float step = Mathf.Min(moveSpeed * Time.fixedDeltaTime, distance - attackRange);
            Vector3 next = position + horizontal.normalized * step;
            if (terrain)
                next.y = GroundHeight(next) + heightAboveGround;
            MoveTo(next);
        }

        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (playerHealth == null)
                playerHealth = player.GetComponent<Nhi_Health>();
            if (playerHealth != null && !playerHealth.IsDead)
                playerHealth.TakeDamage(damage);
        }
    }

    private void SetMoving(bool moving)
    {
        if (animator && hasSpeedParam)
            animator.SetFloat(SpeedHash, moving ? 1f : 0f);
    }

    private float GroundHeight(Vector3 worldPosition) =>
        terrain.SampleHeight(worldPosition) + terrain.transform.position.y;

    private void MoveTo(Vector3 next)
    {
        if (body != null)
            body.MovePosition(next);
        else
            transform.position = next;
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
        if (body != null)
        {
            // Xoay qua Rigidbody (dung cach cho vat the co vat ly, giu noi suy muot).
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, target, 720f * Time.fixedDeltaTime));
        }
        else
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, 720f * Time.fixedDeltaTime);
        }
    }
}
