using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Tuan_EnemyTuan : MonoBehaviour
{
    [Header("Player")]
    public string playerTag = "Player";
    private Transform player;

    [Header("Phạm vi tuần tra")]
    public float patrolRadius = 10f;
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float detectionRange = 15f;

    [Header("Tuần tra")]
    public float waitAtPoint = 2f;
    private Vector3 patrolCenter;
    private Vector3 patrolTarget;
    private float waitTimer;

    [Header("Xoay hướng")]
    public float rotationSpeed = 5f;

    [Header("Animator")]
    public Animator animator;
    public string attackParameter = "IsAttacking";

    private Rigidbody rb;

    private enum EnemyState
    {
        Patrol,
        Chase,
        Attack
    }

    private EnemyState currentState = EnemyState.Patrol;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.isKinematic = true;
        rb.useGravity = false;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        GameObject playerObject =
            GameObject.FindGameObjectWithTag(playerTag);

        if (playerObject != null)
            player = playerObject.transform;

        patrolCenter = transform.position;

        SetNewPatrolTarget();
    }

    private void Update()
    {
        if (player == null)
            return;

        switch (currentState)
        {
            case EnemyState.Patrol:

                float distance = Vector3.Distance(
                    transform.position,
                    player.position
                );

                if (player.CompareTag(playerTag) &&
                    distance <= detectionRange)
                {
                    currentState = EnemyState.Chase;
                }

                break;

            case EnemyState.Chase:

                // Nếu Player đi quá xa thì Enemy quay lại tuần tra
                if (Vector3.Distance(
                    transform.position,
                    player.position) > detectionRange * 2f)
                {
                    currentState = EnemyState.Patrol;
                    SetNewPatrolTarget();
                }

                break;

            case EnemyState.Attack:
                // Đứng yên, chờ Trigger Exit
                break;
        }

        // Điều khiển Bool Animator
        animator.SetBool(
            attackParameter,
            currentState == EnemyState.Attack
        );
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case EnemyState.Patrol:
                Patrol();
                break;

            case EnemyState.Chase:
                ChasePlayer();
                break;

            case EnemyState.Attack:
                // Không di chuyển khi đang tấn công
                break;
        }
    }

    // =========================
    // TUẦN TRA
    // =========================

    private void Patrol()
    {
        if (Vector3.Distance(
            transform.position,
            patrolTarget) < 0.5f)
        {
            waitTimer += Time.fixedDeltaTime;

            if (waitTimer >= waitAtPoint)
            {
                waitTimer = 0f;
                SetNewPatrolTarget();
            }

            return;
        }

        MoveTowards(patrolTarget, patrolSpeed);
    }

    private void SetNewPatrolTarget()
    {
        Vector2 randomPoint =
            Random.insideUnitCircle * patrolRadius;

        patrolTarget = patrolCenter + new Vector3(
            randomPoint.x,
            0f,
            randomPoint.y
        );
    }

    // =========================
    // ĐUỔI THEO PLAYER
    // =========================

    private void ChasePlayer()
    {
        if (player == null)
            return;

        MoveTowards(player.position, chaseSpeed);
    }

    // =========================
    // DI CHUYỂN
    // =========================

    private void MoveTowards(Vector3 target, float speed)
    {
        Vector3 direction = target - rb.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();

        Vector3 newPosition = rb.position +
            direction * speed * Time.fixedDeltaTime;

        rb.MovePosition(newPosition);

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        Quaternion newRotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(newRotation);
    }

    // =========================
    // PLAYER CHẠM ENEMY
    // =========================

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform.root.CompareTag(playerTag))
        {
            currentState = EnemyState.Attack;
        }
    }

    // =========================
    // PLAYER RỜI ENEMY
    // =========================

    private void OnTriggerExit(Collider other)
    {
        if (other.transform.root.CompareTag(playerTag))
        {
            currentState = EnemyState.Chase;
        }
    }

    // =========================
    // HIỂN THỊ PHẠM VI
    // =========================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            Application.isPlaying
                ? patrolCenter
                : transform.position,
            patrolRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );
    }
}
