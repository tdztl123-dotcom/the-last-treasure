using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;
public class PlayerAttack : MonoBehaviour
{
    public Transform attackPoint;
    public float attackRadius = 0.75f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Animator animator;
    public InputAction attack;
    public LayerMask enemyLayer;
    public int damage = 25;
    public float damageDelay = 0.35f;
    public float attackDuration = 1f;

    [SerializeField] private TrailRenderer swordTrail;
    [SerializeField, Min(0f)] private float trailBeforeHit = 0.12f;
    [SerializeField, Min(0f)] private float trailAfterHit = 0.10f;

    private bool isAttacking;
    private void OnEnable()
    {
        if (swordTrail != null)
        {
            swordTrail.emitting = false;
            swordTrail.Clear();
        }

        attack.Enable();

    }

    private void OnDisable()
    {
        attack.Disable();
      

        StopAllCoroutines();
        if (swordTrail != null)
        {
            swordTrail.emitting = false;
            swordTrail.Clear();
        }
        isAttacking = false;
    }

    private void Update()
    {
        
        if (attack.WasPressedThisFrame() && !isAttacking)
        {
            StartCoroutine(ha_attackRoutine());
        }

    }
    private IEnumerator ha_attackRoutine()
    {
        isAttacking = true;

        animator.SetTrigger("attack");
        HarborAudio.PlaySwing(transform);

        float hitTime = Mathf.Max(0f, damageDelay);
        float windupTime = swordTrail != null
            ? Mathf.Max(0f, hitTime - trailBeforeHit)
            : hitTime;
        if (windupTime > 0f)
        {
            yield return new WaitForSeconds(windupTime);
        }

        if (swordTrail != null)
        {
            swordTrail.emitting = true;
        }

        float timeUntilHit = hitTime - windupTime;
        if (timeUntilHit > 0f)
        {
            yield return new WaitForSeconds(timeUntilHit);
        }

        ha_dealDamage();

        float recoveryTime = Mathf.Max(0f, attackDuration - hitTime);
        if (swordTrail != null)
        {
            float followThrough = Mathf.Clamp(trailAfterHit, 0f, recoveryTime);
            if (followThrough > 0f)
            {
                yield return new WaitForSeconds(followThrough);
            }

            swordTrail.emitting = false;
            recoveryTime -= followThrough;
        }

        yield return new WaitForSeconds(recoveryTime);

        isAttacking = false;
    }
    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }
    private void ha_dealDamage()
    {
        Collider[] hits = Physics.OverlapSphere(
            attackPoint.position,
            attackRadius,
            enemyLayer,
            QueryTriggerInteraction.Ignore
        );

        HashSet<EnemyHealth> damagedEnemies =
            new HashSet<EnemyHealth>();

        foreach (Collider hit in hits)
        {
            EnemyHealth enemy =
                hit.GetComponentInParent<EnemyHealth>();

            if (enemy != null && damagedEnemies.Add(enemy))
            {
                HarborAudio.PlayAt(HarborAudio.Cue.Hit, enemy.transform, .85f);
                enemy.ha_takeDamage(damage);
            }
        }
    }
}
