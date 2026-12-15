using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyChase : MonoBehaviour
{
    public Animator animator;
    public Transform player;
    public float modelYawOffset = 180f;

    private NavMeshAgent agent;
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private int damage = 10;

    private PlayerHealth targetHealth;
    private float nextAttackTime;
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        agent.updateRotation = false;
    }
    private void Start()
    {
        targetHealth = player != null
            ? player.GetComponentInParent<PlayerHealth>()
            : FindFirstObjectByType<PlayerHealth>();

        if (targetHealth != null)
            player = targetHealth.transform;
    }
    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (player == null || !agent.isOnNavMesh)
        {
            animator.SetBool("isMoving", false);
            return;
        }

        float distance = Vector3.Distance(transform.position, player.position);

        if (targetHealth != null && distance <= attackRange)
        {
            agent.isStopped = true;
            animator.SetBool("isMoving", false);

            if (Time.time >= nextAttackTime)
            {
                animator.SetTrigger("attack");
                targetHealth.TakeDamage(damage);
                nextAttackTime = Time.time + attackCooldown;
            }

            return;
        }

        agent.isStopped = false;
        agent.SetDestination(player.position);
        animator.SetBool("isMoving", agent.velocity.sqrMagnitude > 0.01f);
        Vector3 direction = agent.desiredVelocity;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction)
                * Quaternion.Euler(0f, modelYawOffset, 0f);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                agent.angularSpeed * Time.deltaTime
            );
        }
    }
}